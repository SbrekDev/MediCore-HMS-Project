using MediCore.Application.Abstractions;
using MediCore.Domain.Common;
using MediCore.Domain.Entities;
using MediCore.Domain.Enums;
using MediCore.Domain.Errors;
using MediCore.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace MediCore.Application.Appointments;

public static class BookAppointment
{
    public sealed record Command(
        Guid PatientId,
        Guid AgendaId,
        Guid? ServiceId,
        Guid? ProfessionalId,
        Guid? TechnicianId,
        Guid? SpecialtyId,
        DateTimeOffset Start,
        bool IsSobreturno = false,
        Guid? InsurerId = null,
        bool OverrideBookingRules = false,
        string? Observations = null);

    public sealed class Handler
    {
        private readonly IApplicationDbContext _context;
        private readonly ICurrentUserService _currentUserService;
        private readonly TimeProvider _timeProvider;

        public Handler(
            IApplicationDbContext context,
            ICurrentUserService currentUserService,
            TimeProvider timeProvider)
        {
            _context = context;
            _currentUserService = currentUserService;
            _timeProvider = timeProvider;
        }

        public async Task<Result<Guid>> HandleAsync(Command command, CancellationToken cancellationToken = default)
        {
            var start = command.Start.ToUniversalTime();
            var requestDate = start.UtcDateTime.Date;
            var requestDateOnly = DateOnly.FromDateTime(requestDate);

            var isDoctor = command.ProfessionalId.HasValue;
            var isTechnician = command.TechnicianId.HasValue;

            if (isDoctor == isTechnician)
            {
                return Result<Guid>.Failure(DomainError.Validation(
                    "Appointment.InvalidPerformer",
                    "Exactly one performer (a doctor or a technician) must be specified."));
            }

            await using var transaction = await _context.BeginTransactionAsync(cancellationToken);

            try
            {
                var (performerExists, patientExists) = isDoctor
                    ? await _context.LockAnchorRowsAsync(command.ProfessionalId!.Value, command.PatientId, cancellationToken)
                    : await _context.LockTechnicianAnchorRowsAsync(command.TechnicianId!.Value, command.PatientId, cancellationToken);

                if (!performerExists)
                {
                    return Result<Guid>.Failure(DomainError.NotFound(
                        isDoctor ? "Professional.NotFound" : "Technician.NotFound",
                        isDoctor
                            ? $"Professional '{command.ProfessionalId}' was not found."
                            : $"Technician '{command.TechnicianId}' was not found."));
                }

                if (!patientExists)
                {
                    return Result<Guid>.Failure(DomainError.NotFound(
                        "Patient.NotFound",
                        $"Patient '{command.PatientId}' was not found."));
                }

                if (command.InsurerId.HasValue)
                {
                    var insurerExists = await _context.Insurers
                        .AnyAsync(i => i.Id == command.InsurerId.Value, cancellationToken);

                    if (!insurerExists)
                    {
                        return Result<Guid>.Failure(DomainError.Validation(
                            "Insurer.NotFound",
                            $"Insurer '{command.InsurerId}' was not found."));
                    }
                }

                var observations = string.IsNullOrWhiteSpace(command.Observations)
                    ? null
                    : command.Observations.Trim();

                if (observations is { Length: > 100 })
                {
                    return Result<Guid>.Failure(DomainError.Validation(
                        "Appointment.ObservationsTooLong",
                        "Observations must be at most 100 characters."));
                }

                var agenda = await _context.Agendas
                    .Include(a => a.Rules)
                    .FirstOrDefaultAsync(a => a.Id == command.AgendaId, cancellationToken);

                if (agenda is null)
                {
                    return Result<Guid>.Failure(DomainError.NotFound(
                        "Agenda.NotFound",
                        $"Agenda '{command.AgendaId}' was not found."));
                }

                var performerBlocks = isDoctor
                    ? await LoadProfessionalBlocksAsync(command.AgendaId, command.ProfessionalId!.Value, cancellationToken)
                    : await LoadTechnicianBlocksAsync(command.AgendaId, command.TechnicianId!.Value, cancellationToken);

                var professionalSpecialtyIds = isDoctor
                    ? await _context.ProfessionalSpecialties
                        .Where(ps => ps.ProfessionalId == command.ProfessionalId)
                        .Select(ps => ps.SpecialtyId)
                        .ToListAsync(cancellationToken)
                    : new List<Guid>();

                var durationResult = await ResolveDurationAsync(command, isDoctor, cancellationToken);
                if (durationResult.IsFailure)
                {
                    return Result<Guid>.Failure(durationResult.Error);
                }

                var durationMinutes = durationResult.Value;

                var exceptions = await _context.AgendaExceptions
                    .Where(e => e.AgendaId == agenda.Id && e.Date == requestDateOnly)
                    .ToListAsync(cancellationToken);

                var dailyNormalCapacity = ComputeDailyNormalCapacity(
                    performerBlocks,
                    exceptions,
                    requestDateOnly,
                    durationMinutes);

                var dayStart = new DateTimeOffset(requestDate, TimeSpan.Zero);
                var dayEnd = dayStart.AddDays(1);

                // Scan one extra day back: an appointment starting the previous day can cross
                // midnight into the requested day and must still be considered for overlap.
                var scanStart = dayStart.AddDays(-1);

                var existingAppointments = await _context.Appointments
                    .Where(a =>
                        (a.ProfessionalId == command.ProfessionalId ||
                         a.TechnicianId == command.TechnicianId ||
                         a.ServiceId == command.ServiceId ||
                         a.PatientId == command.PatientId) &&
                        a.StartDateTime >= scanStart &&
                        a.StartDateTime < dayEnd &&
                        a.Status != AppointmentStatus.Cancelled &&
                        a.Status != AppointmentStatus.Completed &&
                        a.Status != AppointmentStatus.NoShow)
                    .ToListAsync(cancellationToken);

                var existingForScheduler = existingAppointments
                    .Select(a => new ExistingAppointment(
                        a.ProfessionalId,
                        a.TechnicianId,
                        a.ServiceId,
                        a.PatientId,
                        a.StartDateTime,
                        a.StartDateTime.AddMinutes(a.DurationMinutes),
                        a.IsSobreturno))
                    .ToList();

                var schedulingRequest = new SchedulingRequest(
                    command.PatientId,
                    command.ProfessionalId,
                    command.TechnicianId,
                    command.SpecialtyId,
                    command.ServiceId,
                    start,
                    durationMinutes,
                    command.IsSobreturno,
                    _currentUserService.Roles.Any(r => r is "Admin" or "Receptionist"));

                var scheduleContext = new ScheduleContext(
                    existingForScheduler,
                    professionalSpecialtyIds,
                    _timeProvider.GetUtcNow(),
                    dailyNormalCapacity,
                    agenda.MaxSobreturnosPerDay);

                var scheduleResult = AppointmentScheduler.Schedule(schedulingRequest, scheduleContext);
                if (scheduleResult.IsFailure)
                {
                    return Result<Guid>.Failure(scheduleResult.Error);
                }

                var ruleResult = await CheckBookingRulesAsync(command, agenda, start, dayStart, dayEnd, cancellationToken);
                if (ruleResult is not null)
                {
                    return Result<Guid>.Failure(ruleResult);
                }

                var now = _timeProvider.GetUtcNow();
                var userId = _currentUserService.UserId ?? Guid.Empty;

                var appointment = new Appointment(Guid.NewGuid())
                {
                    PatientId = command.PatientId,
                    AgendaId = command.AgendaId,
                    ServiceId = command.ServiceId,
                    ProfessionalId = command.ProfessionalId,
                    TechnicianId = command.TechnicianId,
                    SpecialtyId = command.SpecialtyId,
                    StartDateTime = start,
                    DurationMinutes = durationMinutes,
                    Status = AppointmentStatus.Confirmed,
                    IsSobreturno = command.IsSobreturno,
                    IsLateCancellation = false,
                    InsurerId = command.InsurerId,
                    Observations = observations,
                    CreatedAt = now,
                    CreatedBy = userId,
                    ModifiedAt = now,
                    ModifiedBy = userId
                };

                _context.Appointments.Add(appointment);
                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return Result<Guid>.Success(appointment.Id);
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }

        private async Task<Result<int>> ResolveDurationAsync(Command command, bool isDoctor, CancellationToken cancellationToken)
        {
            if (command.ServiceId.HasValue)
            {
                var service = await _context.Services
                    .FirstOrDefaultAsync(s => s.Id == command.ServiceId && s.AgendaId == command.AgendaId, cancellationToken);

                if (service is null)
                {
                    return Result<int>.Failure(DomainError.NotFound(
                        "Service.NotFound",
                        $"Service '{command.ServiceId}' was not found."));
                }

                return Result<int>.Success(service.DefaultDurationMinutes);
            }

            if (!isDoctor)
            {
                return Result<int>.Failure(DomainError.Validation(
                    "Appointment.ServiceRequiredForTechnician",
                    "A technician performer requires a study service."));
            }

            if (!command.SpecialtyId.HasValue)
            {
                return Result<int>.Failure(DomainError.Validation(
                    "Appointment.SpecialtyRequiredForDoctor",
                    "A doctor performer requires a specialty."));
            }

            var durationOverride = await _context.ProfessionalSpecialties
                .Where(ps => ps.ProfessionalId == command.ProfessionalId && ps.SpecialtyId == command.SpecialtyId)
                .Select(ps => (int?)ps.DurationOverrideMinutes)
                .FirstOrDefaultAsync(cancellationToken);

            var specialtyDefault = await _context.Specialties
                .Where(s => s.Id == command.SpecialtyId)
                .Select(s => (int?)s.DefaultDurationMinutes)
                .FirstOrDefaultAsync(cancellationToken);

            if (specialtyDefault is null)
            {
                return Result<int>.Failure(DomainError.NotFound(
                    "Specialty.NotFound",
                    $"Specialty '{command.SpecialtyId}' was not found."));
            }

            return Result<int>.Success(durationOverride ?? specialtyDefault.Value);
        }

        private async Task<DomainError?> CheckBookingRulesAsync(
            Command command,
            Agenda agenda,
            DateTimeOffset start,
            DateTimeOffset dayStart,
            DateTimeOffset dayEnd,
            CancellationToken cancellationToken)
        {
            var isAdmin = _currentUserService.Roles.Contains("Admin");
            var requestTime = TimeOnly.FromDateTime(start.UtcDateTime);

            if (command.InsurerId.HasValue)
            {
                var blockedByInsurerTimeBlock = agenda.Rules
                    .Where(r =>
                        r.RuleType == AgendaBookingRuleType.InsurerTimeBlock &&
                        r.InsurerId == command.InsurerId.Value &&
                        r.StartTime is not null &&
                        r.EndTime is not null &&
                        requestTime >= r.StartTime &&
                        requestTime < r.EndTime)
                    .Any();

                if (blockedByInsurerTimeBlock && !(command.OverrideBookingRules && isAdmin))
                {
                    return DomainError.Conflict(
                        "Appointment.InsurerTimeBlockNotAllowed",
                        "Patients of this insurer cannot be booked in this time block.");
                }

                var insurerDailyCap = agenda.Rules
                    .Where(r => r.RuleType == AgendaBookingRuleType.InsurerDailyCap && r.InsurerId == command.InsurerId.Value)
                    .Select(r => r.MaxPerDay)
                    .DefaultIfEmpty()
                    .Min();

                if (insurerDailyCap > 0)
                {
                    var insurerAppointmentCount = await _context.Appointments.CountAsync(
                        a =>
                            a.AgendaId == command.AgendaId &&
                            a.InsurerId == command.InsurerId.Value &&
                            a.StartDateTime >= dayStart &&
                            a.StartDateTime < dayEnd &&
                            a.Status != AppointmentStatus.Cancelled,
                        cancellationToken);

                    if (insurerAppointmentCount >= insurerDailyCap && !(command.OverrideBookingRules && isAdmin))
                    {
                        return DomainError.Conflict(
                            "Appointment.InsurerDailyCapExceeded",
                            $"The insurer daily cap of {insurerDailyCap} for this agenda and day has been reached.");
                    }
                }
            }

            var hasPriorAppointment = await _context.Appointments.AnyAsync(
                a =>
                    a.PatientId == command.PatientId &&
                    a.AgendaId == command.AgendaId &&
                    a.StartDateTime < dayStart &&
                    a.Status != AppointmentStatus.Cancelled,
                cancellationToken);

            if (!hasPriorAppointment)
            {
                var canOverride = command.OverrideBookingRules && isAdmin;

                var blockedByTimeBlock = agenda.Rules
                    .Where(r =>
                        r.RuleType == AgendaBookingRuleType.FirstTimeTimeBlock &&
                        r.StartTime is not null &&
                        r.EndTime is not null &&
                        requestTime >= r.StartTime &&
                        requestTime < r.EndTime)
                    .Any();

                if (blockedByTimeBlock && !canOverride)
                {
                    return DomainError.Conflict(
                        "Appointment.FirstTimeTimeBlockNotAllowed",
                        "First-time patients cannot be booked in this time block.");
                }

                var firstTimeDailyCap = agenda.Rules
                    .Where(r => r.RuleType == AgendaBookingRuleType.FirstTimeDailyCap)
                    .Select(r => r.MaxPerDay)
                    .DefaultIfEmpty()
                    .Min();

                if (firstTimeDailyCap > 0 && !canOverride)
                {
                    var alreadyBookedToday = await _context.Appointments.AnyAsync(
                        a =>
                            a.PatientId == command.PatientId &&
                            a.AgendaId == command.AgendaId &&
                            a.StartDateTime >= dayStart &&
                            a.StartDateTime < dayEnd &&
                            a.Status != AppointmentStatus.Cancelled,
                        cancellationToken);

                    if (!alreadyBookedToday)
                    {
                        var firstTimeCount = await CountFirstTimePatientsAsync(command.AgendaId, dayStart, dayEnd, cancellationToken);

                        if (firstTimeCount >= firstTimeDailyCap)
                        {
                            return DomainError.Conflict(
                                "Appointment.FirstTimeDailyCapExceeded",
                                $"The first-time patient daily cap of {firstTimeDailyCap} for this agenda and day has been reached.");
                        }
                    }
                }
            }

            if (command.OverrideBookingRules && !isAdmin)
            {
                return DomainError.Forbidden(
                    "Appointment.BookingRuleOverrideNotAuthorized",
                    "Only Admin users can override booking rules.");
            }

            return null;
        }

        private async Task<int> CountFirstTimePatientsAsync(
            Guid agendaId,
            DateTimeOffset dayStart,
            DateTimeOffset dayEnd,
            CancellationToken cancellationToken)
        {
            var dayPatientIds = await _context.Appointments
                .Where(a =>
                    a.AgendaId == agendaId &&
                    a.StartDateTime >= dayStart &&
                    a.StartDateTime < dayEnd &&
                    a.Status != AppointmentStatus.Cancelled)
                .Select(a => a.PatientId)
                .Distinct()
                .ToListAsync(cancellationToken);

            var firstTimeCount = 0;
            foreach (var patientId in dayPatientIds)
            {
                var hasPrior = await _context.Appointments.AnyAsync(
                    a =>
                        a.PatientId == patientId &&
                        a.AgendaId == agendaId &&
                        a.StartDateTime < dayStart &&
                        a.Status != AppointmentStatus.Cancelled,
                    cancellationToken);

                if (!hasPrior)
                {
                    firstTimeCount++;
                }
            }

            return firstTimeCount;
        }

        private async Task<List<Block>> LoadProfessionalBlocksAsync(
            Guid agendaId,
            Guid professionalId,
            CancellationToken cancellationToken)
        {
            return await _context.AgendaProfessionals
                .Where(m => m.AgendaId == agendaId && m.ProfessionalId == professionalId)
                .SelectMany(m => m.Blocks)
                .Select(b => new Block(b.DayOfWeek, b.Start, b.End))
                .ToListAsync(cancellationToken);
        }

        private async Task<List<Block>> LoadTechnicianBlocksAsync(
            Guid agendaId,
            Guid technicianId,
            CancellationToken cancellationToken)
        {
            return await _context.AgendaTechnicians
                .Where(m => m.AgendaId == agendaId && m.TechnicianId == technicianId)
                .SelectMany(m => m.Blocks)
                .Select(b => new Block(b.DayOfWeek, b.Start, b.End))
                .ToListAsync(cancellationToken);
        }

        private static int ComputeDailyNormalCapacity(
            IEnumerable<Block> blocks,
            IEnumerable<AgendaException> exceptions,
            DateOnly date,
            int durationMinutes)
        {
            if (durationMinutes <= 0)
            {
                return 0;
            }

            if (exceptions.Any(e => e.IsFullDay))
            {
                return 0;
            }

            var exceptionIntervals = exceptions
                .Where(e => !e.IsFullDay)
                .Select(e => (Start: e.Start!.Value, End: e.End!.Value))
                .ToList();

            var availableWindows = new List<AvailabilityWindow>();

            foreach (var block in blocks.Where(b => b.DayOfWeek == date.DayOfWeek).OrderBy(b => b.Start))
            {
                var current = block.Start;
                var blockEnd = block.End;

                foreach (var interval in exceptionIntervals
                    .Where(i => i.End > current && i.Start < blockEnd)
                    .OrderBy(i => i.Start))
                {
                    if (interval.Start > current)
                    {
                        availableWindows.Add(new AvailabilityWindow(current, Min(interval.Start, blockEnd)));
                        current = interval.End;

                        if (current >= blockEnd)
                        {
                            break;
                        }
                    }
                    else
                    {
                        current = Max(current, interval.End);

                        if (current >= blockEnd)
                        {
                            break;
                        }
                    }
                }

                if (current < blockEnd)
                {
                    availableWindows.Add(new AvailabilityWindow(current, blockEnd));
                }
            }

            return availableWindows.Sum(w => (int)((w.End - w.Start).TotalMinutes / durationMinutes));
        }

        private sealed record Block(DayOfWeek DayOfWeek, TimeOnly Start, TimeOnly End);

        private sealed record AvailabilityWindow(TimeOnly Start, TimeOnly End);

        private static TimeOnly Min(TimeOnly a, TimeOnly b) => a < b ? a : b;

        private static TimeOnly Max(TimeOnly a, TimeOnly b) => a > b ? a : b;
    }
}
