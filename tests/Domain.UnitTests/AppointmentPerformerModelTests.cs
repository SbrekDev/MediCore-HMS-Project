using FluentAssertions;
using MediCore.Domain.Entities;

namespace MediCore.Domain.UnitTests;

public class AppointmentPerformerModelTests
{
    private static readonly Guid AgendaId = Guid.NewGuid();
    private static readonly Guid ProfessionalId = Guid.NewGuid();
    private static readonly Guid TechnicianId = Guid.NewGuid();
    private static readonly Guid SpecialtyId = Guid.NewGuid();

    private static Appointment DoctorAppointment() => new(Guid.NewGuid())
    {
        AgendaId = AgendaId,
        ProfessionalId = ProfessionalId,
        TechnicianId = null,
        SpecialtyId = SpecialtyId
    };

    private static Appointment TechnicianAppointment() => new(Guid.NewGuid())
    {
        AgendaId = AgendaId,
        ProfessionalId = null,
        TechnicianId = TechnicianId,
        SpecialtyId = null
    };

    [Fact]
    public void Doctor_performer_has_exactly_one_performer()
    {
        DoctorAppointment().HasExactlyOnePerformer.Should().BeTrue();
    }

    [Fact]
    public void Technician_performer_has_exactly_one_performer()
    {
        TechnicianAppointment().HasExactlyOnePerformer.Should().BeTrue();
    }

    [Fact]
    public void Both_performers_is_invalid()
    {
        var appointment = DoctorAppointment();
        appointment.TechnicianId = TechnicianId;

        appointment.HasExactlyOnePerformer.Should().BeFalse();
    }

    [Fact]
    public void No_performer_is_invalid()
    {
        var appointment = DoctorAppointment();
        appointment.ProfessionalId = null;

        appointment.HasExactlyOnePerformer.Should().BeFalse();
    }

    [Fact]
    public void Doctor_requires_a_specialty()
    {
        var appointment = DoctorAppointment();
        appointment.SpecialtyId = null;

        appointment.IsSpecialtyValidForPerformer.Should().BeFalse();
    }

    [Fact]
    public void Technician_with_a_specialty_is_invalid()
    {
        var appointment = TechnicianAppointment();
        appointment.SpecialtyId = SpecialtyId;

        appointment.IsSpecialtyValidForPerformer.Should().BeFalse();
    }

    [Fact]
    public void Doctor_with_a_specialty_is_valid()
    {
        DoctorAppointment().IsSpecialtyValidForPerformer.Should().BeTrue();
    }

    [Fact]
    public void Technician_without_a_specialty_is_valid()
    {
        TechnicianAppointment().IsSpecialtyValidForPerformer.Should().BeTrue();
    }
}
