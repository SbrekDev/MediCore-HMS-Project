using MediCore.Application.Abstractions;
using MediCore.Domain.Entities;
using MediCore.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace MediCore.Application.Studies;

/// <summary>
/// Creates the study record for a study-service appointment the moment the patient is
/// marked as attended (Completed). The attribution is copied from the appointment, so the
/// only thing left manual is uploading the images/reports. Idempotent: a study can only be
/// auto-registered once per appointment.
/// </summary>
public static class StudyAutoRegistration
{
    public static async Task EnsureAsync(
        IApplicationDbContext context,
        Appointment appointment,
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (appointment.ServiceId is null || appointment.Status != AppointmentStatus.Completed)
        {
            return;
        }

        var alreadyExists = await context.Studies
            .AnyAsync(s => s.AppointmentId == appointment.Id, cancellationToken);
        if (alreadyExists)
        {
            return;
        }

        var serviceName = await context.Services
            .Where(s => s.Id == appointment.ServiceId)
            .Select(s => s.Name)
            .FirstOrDefaultAsync(cancellationToken);

        var now = DateTimeOffset.UtcNow;
        context.Studies.Add(new Study(Guid.NewGuid())
        {
            PatientId = appointment.PatientId,
            ServiceId = appointment.ServiceId,
            AppointmentId = appointment.Id,
            InsurerId = appointment.InsurerId,
            ProfessionalId = appointment.ProfessionalId,
            TechnicianId = appointment.TechnicianId,
            Title = string.IsNullOrWhiteSpace(serviceName) ? "Estudio" : serviceName,
            StudyDate = appointment.StartDateTime,
            Status = StudyStatus.Pending,
            CreatedAt = now,
            CreatedBy = actorUserId,
            ModifiedAt = now,
            ModifiedBy = actorUserId
        });
    }
}
