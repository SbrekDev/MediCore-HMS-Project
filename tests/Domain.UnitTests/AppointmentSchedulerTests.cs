using FluentAssertions;
using MediCore.Domain.Scheduling;

namespace MediCore.Domain.UnitTests;

public class AppointmentSchedulerTests
{
    private static readonly Guid ProfessionalId = Guid.NewGuid();
    private static readonly Guid TechnicianId = Guid.NewGuid();
    private static readonly Guid OtherTechnicianId = Guid.NewGuid();
    private static readonly Guid SpecialtyId = Guid.NewGuid();
    private static readonly Guid ServiceId = Guid.NewGuid();
    private static readonly DateTimeOffset Day = new(2026, 10, 20, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Now = new(2026, 10, 19, 0, 0, 0, TimeSpan.Zero);

    private static SchedulingRequest DoctorRequest(DateTimeOffset start, int duration = 30, bool isSobreturno = false, bool reception = true) =>
        new(Guid.NewGuid(), ProfessionalId, TechnicianId: null, SpecialtyId, ServiceId: null, start, duration, isSobreturno, reception);

    [Fact]
    public void Schedule_rejects_professional_overlap()
    {
        var context = new ScheduleContext(
        [
            new ExistingAppointment(ProfessionalId, TechnicianId: null, ServiceId: null, Guid.NewGuid(), Day.AddHours(10), Day.AddHours(10).AddMinutes(30), IsSobreturno: false)
        ], [SpecialtyId], Now, DailyNormalCapacity: 8, MaxSobreturnosPerDay: 2);
        var request = DoctorRequest(Day.AddHours(10).AddMinutes(15));

        var result = AppointmentScheduler.Schedule(request, context);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Appointment.ProfessionalOverlap");
    }

    [Fact]
    public void Schedule_allows_adjacent_appointment_after_existing()
    {
        var context = new ScheduleContext(
        [
            new ExistingAppointment(ProfessionalId, TechnicianId: null, ServiceId: null, Guid.NewGuid(), Day.AddHours(10), Day.AddHours(10).AddMinutes(30), IsSobreturno: false)
        ], [SpecialtyId], Now, DailyNormalCapacity: 8, MaxSobreturnosPerDay: 2);
        var request = DoctorRequest(Day.AddHours(10).AddMinutes(30));

        var result = AppointmentScheduler.Schedule(request, context);

        result.IsSuccess.Should().BeTrue();
        result.Value.Start.Should().Be(Day.AddHours(10).AddMinutes(30));
        result.Value.End.Should().Be(Day.AddHours(11));
    }

    [Fact]
    public void Schedule_allows_adjacent_appointment_before_existing()
    {
        var context = new ScheduleContext(
        [
            new ExistingAppointment(ProfessionalId, TechnicianId: null, ServiceId: null, Guid.NewGuid(), Day.AddHours(10).AddMinutes(30), Day.AddHours(11), IsSobreturno: false)
        ], [SpecialtyId], Now, DailyNormalCapacity: 8, MaxSobreturnosPerDay: 2);
        var request = DoctorRequest(Day.AddHours(10));

        var result = AppointmentScheduler.Schedule(request, context);

        result.IsSuccess.Should().BeTrue();
        result.Value.Start.Should().Be(Day.AddHours(10));
        result.Value.End.Should().Be(Day.AddHours(10).AddMinutes(30));
    }

    [Fact]
    public void Schedule_rejects_patient_overlap_across_professionals()
    {
        var patientId = Guid.NewGuid();
        var context = new ScheduleContext(
        [
            new ExistingAppointment(Guid.NewGuid(), TechnicianId: null, ServiceId: null, patientId, Day.AddHours(10), Day.AddHours(10).AddMinutes(30), IsSobreturno: false)
        ], [SpecialtyId], Now, DailyNormalCapacity: 8, MaxSobreturnosPerDay: 2);
        var request = new SchedulingRequest(patientId, ProfessionalId, TechnicianId: null, SpecialtyId, ServiceId: null, Day.AddHours(10).AddMinutes(10), 30, IsSobreturno: false, BookedByReceptionStaff: true);

        var result = AppointmentScheduler.Schedule(request, context);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Appointment.PatientOverlap");
    }

    [Fact]
    public void Schedule_rejects_specialty_not_held_by_professional()
    {
        var context = new ScheduleContext([], [SpecialtyId], Now, DailyNormalCapacity: 8, MaxSobreturnosPerDay: 2);
        var request = new SchedulingRequest(Guid.NewGuid(), ProfessionalId, TechnicianId: null, Guid.NewGuid(), ServiceId: null, Day.AddHours(10), 30, IsSobreturno: false, BookedByReceptionStaff: true);

        var result = AppointmentScheduler.Schedule(request, context);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Appointment.SpecialtyNotHeld");
    }

    [Fact]
    public void Schedule_rejects_booking_less_than_two_hours_from_now()
    {
        var context = new ScheduleContext([], [SpecialtyId], Now, DailyNormalCapacity: 8, MaxSobreturnosPerDay: 2);
        var request = DoctorRequest(Now.AddHours(1));

        var result = AppointmentScheduler.Schedule(request, context);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Appointment.OutsideBookingWindow");
    }

    [Fact]
    public void Schedule_rejects_booking_more_than_90_days_ahead()
    {
        var context = new ScheduleContext([], [SpecialtyId], Now, DailyNormalCapacity: 8, MaxSobreturnosPerDay: 2);
        var request = DoctorRequest(Now.AddDays(91));

        var result = AppointmentScheduler.Schedule(request, context);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Appointment.OutsideBookingWindow");
    }

    [Fact]
    public void Schedule_allows_booking_within_window()
    {
        var context = new ScheduleContext([], [SpecialtyId], Now, DailyNormalCapacity: 8, MaxSobreturnosPerDay: 2);
        var request = DoctorRequest(Now.AddDays(3));

        var result = AppointmentScheduler.Schedule(request, context);

        result.IsSuccess.Should().BeTrue();
        result.Value.Start.Should().Be(Now.AddDays(3));
        result.Value.End.Should().Be(Now.AddDays(3).AddMinutes(30));
    }

    [Fact]
    public void Schedule_allows_sobreturno_for_reception_staff_beyond_capacity_within_cap()
    {
        var context = new ScheduleContext(
        [
            new ExistingAppointment(ProfessionalId, TechnicianId: null, ServiceId: null, Guid.NewGuid(), Day.AddHours(10), Day.AddHours(10).AddMinutes(30), IsSobreturno: false)
        ], [SpecialtyId], Now, DailyNormalCapacity: 1, MaxSobreturnosPerDay: 2);
        var request = DoctorRequest(Day.AddHours(10), isSobreturno: true);

        var result = AppointmentScheduler.Schedule(request, context);

        result.IsSuccess.Should().BeTrue();
        result.Value.IsSobreturno.Should().BeTrue();
    }

    [Fact]
    public void Schedule_rejects_sobreturno_for_non_reception_staff()
    {
        var context = new ScheduleContext(
        [
            new ExistingAppointment(ProfessionalId, TechnicianId: null, ServiceId: null, Guid.NewGuid(), Day.AddHours(10), Day.AddHours(10).AddMinutes(30), IsSobreturno: false)
        ], [SpecialtyId], Now, DailyNormalCapacity: 1, MaxSobreturnosPerDay: 2);
        var request = DoctorRequest(Day.AddHours(10), isSobreturno: true, reception: false);

        var result = AppointmentScheduler.Schedule(request, context);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Appointment.SobreturnoNotAuthorized");
    }

    [Fact]
    public void Schedule_rejects_sobreturno_when_daily_cap_reached()
    {
        var context = new ScheduleContext(
        [
            new ExistingAppointment(ProfessionalId, TechnicianId: null, ServiceId: null, Guid.NewGuid(), Day.AddHours(10), Day.AddHours(10).AddMinutes(30), IsSobreturno: false),
            new ExistingAppointment(ProfessionalId, TechnicianId: null, ServiceId: null, Guid.NewGuid(), Day.AddHours(10), Day.AddHours(10).AddMinutes(30), IsSobreturno: true)
        ], [SpecialtyId], Now, DailyNormalCapacity: 1, MaxSobreturnosPerDay: 1);
        var request = DoctorRequest(Day.AddHours(10), isSobreturno: true);

        var result = AppointmentScheduler.Schedule(request, context);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Appointment.SobreturnoCapExceeded");
    }

    [Fact]
    public void Schedule_rejects_sobreturno_when_normal_capacity_remains()
    {
        var context = new ScheduleContext(
        [
            new ExistingAppointment(ProfessionalId, TechnicianId: null, ServiceId: null, Guid.NewGuid(), Day.AddHours(10), Day.AddHours(10).AddMinutes(30), IsSobreturno: false)
        ], [SpecialtyId], Now, DailyNormalCapacity: 2, MaxSobreturnosPerDay: 2);
        var request = DoctorRequest(Day.AddHours(10), isSobreturno: true);

        var result = AppointmentScheduler.Schedule(request, context);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Appointment.SobreturnoWithinNormalCapacity");
    }

    [Fact]
    public void Schedule_rejects_when_no_performer_is_specified()
    {
        var context = new ScheduleContext([], [SpecialtyId], Now, DailyNormalCapacity: 8, MaxSobreturnosPerDay: 2);
        var request = new SchedulingRequest(Guid.NewGuid(), ProfessionalId: null, TechnicianId: null, SpecialtyId: null, ServiceId: null, Day.AddHours(10), 30, IsSobreturno: false, BookedByReceptionStaff: true);

        var result = AppointmentScheduler.Schedule(request, context);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Appointment.InvalidPerformer");
    }

    [Fact]
    public void Schedule_rejects_when_both_performers_are_specified()
    {
        var context = new ScheduleContext([], [SpecialtyId], Now, DailyNormalCapacity: 8, MaxSobreturnosPerDay: 2);
        var request = new SchedulingRequest(Guid.NewGuid(), ProfessionalId, TechnicianId, SpecialtyId, ServiceId: null, Day.AddHours(10), 30, IsSobreturno: false, BookedByReceptionStaff: true);

        var result = AppointmentScheduler.Schedule(request, context);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Appointment.InvalidPerformer");
    }

    [Fact]
    public void Schedule_rejects_doctor_without_specialty()
    {
        var context = new ScheduleContext([], [SpecialtyId], Now, DailyNormalCapacity: 8, MaxSobreturnosPerDay: 2);
        var request = new SchedulingRequest(Guid.NewGuid(), ProfessionalId, TechnicianId: null, SpecialtyId: null, ServiceId: null, Day.AddHours(10), 30, IsSobreturno: false, BookedByReceptionStaff: true);

        var result = AppointmentScheduler.Schedule(request, context);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Appointment.SpecialtyRequiredForDoctor");
    }

    [Fact]
    public void Schedule_rejects_technician_with_specialty()
    {
        var context = new ScheduleContext([], [], Now, DailyNormalCapacity: 8, MaxSobreturnosPerDay: 2);
        var request = new SchedulingRequest(Guid.NewGuid(), ProfessionalId: null, TechnicianId, SpecialtyId, ServiceId: null, Day.AddHours(10), 30, IsSobreturno: false, BookedByReceptionStaff: true);

        var result = AppointmentScheduler.Schedule(request, context);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Appointment.SpecialtyNotAllowedForTechnician");
    }

    [Fact]
    public void Schedule_allows_technician_booking_without_specialty()
    {
        var context = new ScheduleContext([], [], Now, DailyNormalCapacity: 8, MaxSobreturnosPerDay: 2);
        var request = new SchedulingRequest(Guid.NewGuid(), ProfessionalId: null, TechnicianId, SpecialtyId: null, ServiceId: null, Day.AddHours(10), 30, IsSobreturno: false, BookedByReceptionStaff: true);

        var result = AppointmentScheduler.Schedule(request, context);

        result.IsSuccess.Should().BeTrue();
        result.Value.Start.Should().Be(Day.AddHours(10));
    }

    [Fact]
    public void Schedule_rejects_technician_overlap()
    {
        var context = new ScheduleContext(
        [
            new ExistingAppointment(ProfessionalId: null, TechnicianId, ServiceId: null, Guid.NewGuid(), Day.AddHours(10), Day.AddHours(10).AddMinutes(30), IsSobreturno: false)
        ], [], Now, DailyNormalCapacity: 8, MaxSobreturnosPerDay: 2);
        var request = new SchedulingRequest(Guid.NewGuid(), ProfessionalId: null, TechnicianId, SpecialtyId: null, ServiceId: null, Day.AddHours(10).AddMinutes(15), 30, IsSobreturno: false, BookedByReceptionStaff: true);

        var result = AppointmentScheduler.Schedule(request, context);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Appointment.TechnicianOverlap");
    }

    [Fact]
    public void Schedule_rejects_service_overlap()
    {
        var context = new ScheduleContext(
        [
            new ExistingAppointment(ProfessionalId, TechnicianId: null, ServiceId, Guid.NewGuid(), Day.AddHours(10), Day.AddHours(10).AddMinutes(30), IsSobreturno: false)
        ], [], Now, DailyNormalCapacity: 8, MaxSobreturnosPerDay: 2);
        var request = new SchedulingRequest(Guid.NewGuid(), ProfessionalId: null, TechnicianId, SpecialtyId: null, ServiceId, Day.AddHours(10).AddMinutes(15), 30, IsSobreturno: false, BookedByReceptionStaff: true);

        var result = AppointmentScheduler.Schedule(request, context);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Appointment.ServiceOverlap");
    }

    [Fact]
    public void Schedule_ignores_service_overlap_when_service_id_is_null()
    {
        var context = new ScheduleContext(
        [
            new ExistingAppointment(ProfessionalId: null, TechnicianId: OtherTechnicianId, ServiceId: null, Guid.NewGuid(), Day.AddHours(10), Day.AddHours(10).AddMinutes(30), IsSobreturno: false)
        ], [], Now, DailyNormalCapacity: 8, MaxSobreturnosPerDay: 2);
        var request = new SchedulingRequest(Guid.NewGuid(), ProfessionalId: null, TechnicianId, SpecialtyId: null, ServiceId: null, Day.AddHours(10).AddMinutes(15), 30, IsSobreturno: false, BookedByReceptionStaff: true);

        var result = AppointmentScheduler.Schedule(request, context);

        result.IsSuccess.Should().BeTrue();
    }
}
