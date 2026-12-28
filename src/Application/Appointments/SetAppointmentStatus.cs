using MediCore.Application.Abstractions;
using MediCore.Domain.Common;
using MediCore.Application.Studies;
using MediCore.Domain.Entities;
using MediCore.Domain.Enums;
using MediCore.Domain.Errors;
using Microsoft.EntityFrameworkCore;

namespace MediCore.Application.Appointments;

/// <summary>
/// Moves a non-terminal appointment to another waiting-room state. Admin/Receptionist may change
/// any appointment; a Professional only their own. The "late" and "no-show" states are only
/// available once the scheduled time has passed.
/// </summary>
public static class SetAppointmentStatus
{
    public sealed record Command(Guid AppointmentId, AppointmentStatus Status);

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
            var appointment = await _context.Appointments
                .FirstOrDefaultAsync(a => a.Id == command.AppointmentId, cancellationToken);

            if (appointment is null)
            {
                return Result<Guid>.Failure(DomainError.NotFound(
                    "Appointment.NotFound",
                    $"Appointment '{command.AppointmentId}' was not found."));
            }

            if (!CanModify(appointment))
            {
                return Result<Guid>.Failure(DomainError.Forbidden(
                    "Appointment.NotOwner",
                    "A professional can only change the status of their own appointments."));
            }

            if (appointment.Status.IsTerminal())
            {
                return Result<Guid>.Failure(DomainError.Conflict(
                    "Appointment.InvalidState",
                    $"Appointment is already {appointment.Status}; its status can no longer change."));
            }

            if (command.Status is AppointmentStatus.PatientLate
                or AppointmentStatus.DoctorLate
                or AppointmentStatus.NoShow
                && appointment.StartDateTime > _timeProvider.GetUtcNow())
            {
                return Result<Guid>.Failure(DomainError.Conflict(
                    "Appointment.NotYetDue",
                    "This status is only available once the scheduled time has passed."));
            }

            appointment.Status = command.Status;
            appointment.ModifiedAt = _timeProvider.GetUtcNow();
            appointment.ModifiedBy = _currentUserService.UserId ?? Guid.Empty;

            await StudyAutoRegistration.EnsureAsync(
                _context,
                appointment,
                _currentUserService.UserId ?? Guid.Empty,
                cancellationToken);

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                return Result<Guid>.Failure(DomainError.Conflict(
                    "Appointment.InvalidState",
                    "The appointment was modified concurrently; retry."));
            }

            return Result<Guid>.Success(appointment.Id);
        }

        private bool CanModify(Appointment appointment)
        {
            if (_currentUserService.Roles.Any(r => r is "Admin" or "Receptionist"))
            {
                return true;
            }

            return _currentUserService.ProfessionalId is not null &&
                   _currentUserService.ProfessionalId == appointment.ProfessionalId;
        }
    }
}
