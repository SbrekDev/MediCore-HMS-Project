using MediCore.Api.Authorization;
using MediCore.Api.Endpoints;
using MediCore.Application;
using MediCore.Application.Agendas;
using MediCore.Application.Appointments;
using MediCore.Application.Dashboard;
using MediCore.Application.Insurers;
using MediCore.Application.Patients;
using MediCore.Application.Professionals;
using MediCore.Application.Specialties;
using MediCore.Application.Studies;
using MediCore.Application.Technicians;

namespace MediCore.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddApi(this IServiceCollection services)
    {
        services.AddApplication();
        services.AddMediCoreAuthorizationPolicies();
        services.AddScoped<CreatePatient.Handler>();
        services.AddScoped<ListPatients.Handler>();
        services.AddScoped<GetPatient.Handler>();
        services.AddScoped<UpdatePatient.Handler>();
        services.AddScoped<AddCoverage.Handler>();
        services.AddScoped<RecordConsent.Handler>();
        services.AddScoped<AssignProfessionalSpecialty.Handler>();
        services.AddScoped<CreateProfessional.Handler>();
        services.AddScoped<ListProfessionals.Handler>();
        services.AddScoped<GetProfessional.Handler>();
        services.AddScoped<UpdateProfessional.Handler>();
        services.AddScoped<CreateTechnician.Handler>();
        services.AddScoped<ListTechnicians.Handler>();
        services.AddScoped<UpdateTechnician.Handler>();
        services.AddScoped<ListSpecialties.Handler>();
        services.AddScoped<ToggleSpecialtyActive.Handler>();
        services.AddScoped<ListInsurers.Handler>();
        services.AddScoped<CreateAgenda.Handler>();
        services.AddScoped<ListAgendas.Handler>();
        services.AddScoped<GetCatalogAgenda.Handler>();
        services.AddScoped<GetAgendaAvailability.Handler>();
        services.AddScoped<ListAgendaPerformers.Handler>();
        services.AddScoped<UpdateCatalogAgenda.Handler>();
        services.AddScoped<DeleteAgenda.Handler>();
        services.AddScoped<CreateService.Handler>();
        services.AddScoped<ListServices.Handler>();
        services.AddScoped<UpdateService.Handler>();
        services.AddScoped<DeleteService.Handler>();
        services.AddScoped<AssignAgendaProfessional.Handler>();
        services.AddScoped<AssignAgendaTechnician.Handler>();
        services.AddScoped<RemoveAgendaProfessional.Handler>();
        services.AddScoped<RemoveAgendaTechnician.Handler>();
        services.AddScoped<UpdateCatalogAgendaAvailability.Handler>();
        services.AddScoped<UpdateAgendaProfessionalBlocks.Handler>();
        services.AddScoped<UpdateAgendaTechnicianBlocks.Handler>();
        services.AddScoped<CreateCatalogAgendaException.Handler>();
        services.AddScoped<DeleteCatalogAgendaException.Handler>();
        services.AddScoped<BookAppointment.Handler>();
        services.AddScoped<RescheduleAppointment.Handler>();
        services.AddScoped<ListAppointments.Handler>();
        services.AddScoped<CancelAppointment.Handler>();
        services.AddScoped<CompleteAppointment.Handler>();
        services.AddScoped<MarkNoShow.Handler>();
        services.AddScoped<SetAppointmentStatus.Handler>();
        services.AddScoped<GetDashboardSummary.Handler>();
        services.AddScoped<CreateStudy.Handler>();
        services.AddScoped<AddStudyFiles.Handler>();
        services.AddScoped<ListStudies.Handler>();
        services.AddScoped<GetStudyFile.Handler>();
        services.AddScoped<GetStudy.Handler>();
        services.AddScoped<UpdateStudy.Handler>();
        services.AddScoped<DeleteStudy.Handler>();
        return services;
    }

    public static IApplicationBuilder UseApiMiddleware(this IApplicationBuilder app)
    {
        app.UseAuthentication();
        app.UseAuthorization();
        return app;
    }

    public static IEndpointRouteBuilder MapApiEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapAuthEndpoints();
        app.MapAgendaCatalogEndpoints();
        app.MapAppointmentEndpoints();
        app.MapDashboardEndpoints();
        app.MapInsurerEndpoints();
        app.MapPatientEndpoints();
        app.MapProfessionalEndpoints();
        app.MapSpecialtyEndpoints();
        app.MapStudyEndpoints();
        app.MapTechnicianEndpoints();
        return app;
    }
}
