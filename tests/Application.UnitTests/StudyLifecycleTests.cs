using FluentAssertions;
using MediCore.Application.Abstractions;
using MediCore.Application.Studies;
using MediCore.Domain.Entities;
using MediCore.Domain.Enums;
using MediCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MediCore.Application.UnitTests;

public class StudyLifecycleTests
{
    private static readonly byte[] SampleBytes = new byte[] { 1, 2, 3, 4, 5 };

    [Fact]
    public async Task Update_study_changes_metadata()
    {
        var fixture = await CreateFixtureAsync();
        var patientId = await fixture.AddPatientAsync();
        var studyId = await fixture.CreateStudyAsync(patientId);

        var result = await fixture.UpdateStudy.HandleAsync(new UpdateStudy.Command(
            studyId,
            "Título corregido",
            "Nueva descripción",
            new DateTimeOffset(2025, 2, 1, 0, 0, 0, TimeSpan.Zero),
            StudyStatus.Completed));

        result.IsSuccess.Should().BeTrue();

        var study = await fixture.Context.Studies.SingleAsync(s => s.Id == studyId);
        study.Title.Should().Be("Título corregido");
        study.Description.Should().Be("Nueva descripción");
        study.Status.Should().Be(StudyStatus.Completed);
    }

    [Fact]
    public async Task Update_study_rejects_empty_title()
    {
        var fixture = await CreateFixtureAsync();
        var patientId = await fixture.AddPatientAsync();
        var studyId = await fixture.CreateStudyAsync(patientId);

        var result = await fixture.UpdateStudy.HandleAsync(new UpdateStudy.Command(
            studyId,
            "",
            null,
            new DateTimeOffset(2025, 2, 1, 0, 0, 0, TimeSpan.Zero),
            StudyStatus.Pending));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Study.TitleRequired");
    }

    [Fact]
    public async Task Delete_study_removes_row_files_and_storage()
    {
        var fixture = await CreateFixtureAsync();
        var patientId = await fixture.AddPatientAsync();
        var studyId = await fixture.CreateStudyAsync(patientId);

        var result = await fixture.DeleteStudy.HandleAsync(new DeleteStudy.Command(studyId));

        result.IsSuccess.Should().BeTrue();
        (await fixture.Context.Studies.AnyAsync(s => s.Id == studyId)).Should().BeFalse();
        (await fixture.Context.StudyFiles.AnyAsync(f => f.StudyId == studyId)).Should().BeFalse();
        fixture.Storage.Saved.Should().BeEmpty();
    }

    [Fact]
    public async Task Get_study_returns_metadata_and_files()
    {
        var fixture = await CreateFixtureAsync();
        var patientId = await fixture.AddPatientAsync();
        var studyId = await fixture.CreateStudyAsync(patientId);

        var result = await fixture.GetStudy.HandleAsync(studyId);

        result.IsSuccess.Should().BeTrue();
        result.Value.Id.Should().Be(studyId);
        result.Value.Title.Should().Be("Estudio original");
        result.Value.Files.Should().HaveCount(1);
    }

    [Fact]
    public async Task Auto_registration_creates_a_study_for_a_completed_service_appointment()
    {
        var fixture = await CreateFixtureAsync();
        var patientId = await fixture.AddPatientAsync();
        var serviceId = await fixture.AddServiceAsync("Ecografía");

        var appointment = new Appointment(Guid.NewGuid())
        {
            AgendaId = Guid.NewGuid(),
            PatientId = patientId,
            ServiceId = serviceId,
            ProfessionalId = Guid.NewGuid(),
            InsurerId = Guid.NewGuid(),
            StartDateTime = new DateTimeOffset(2025, 3, 1, 10, 0, 0, TimeSpan.Zero),
            Status = AppointmentStatus.Completed
        };

        await StudyAutoRegistration.EnsureAsync(fixture.Context, appointment, Guid.Empty);
        await fixture.Context.SaveChangesAsync();

        var study = await fixture.Context.Studies.SingleAsync(s => s.AppointmentId == appointment.Id);
        study.PatientId.Should().Be(patientId);
        study.ServiceId.Should().Be(serviceId);
        study.ProfessionalId.Should().Be(appointment.ProfessionalId);
        study.InsurerId.Should().Be(appointment.InsurerId);
        study.Title.Should().Be("Ecografía");
        study.Status.Should().Be(StudyStatus.Pending);
    }

    [Fact]
    public async Task Auto_registration_is_idempotent_per_appointment()
    {
        var fixture = await CreateFixtureAsync();
        var patientId = await fixture.AddPatientAsync();
        var serviceId = await fixture.AddServiceAsync("Radiología");

        var appointment = new Appointment(Guid.NewGuid())
        {
            AgendaId = Guid.NewGuid(),
            PatientId = patientId,
            ServiceId = serviceId,
            StartDateTime = new DateTimeOffset(2025, 3, 2, 0, 0, 0, TimeSpan.Zero),
            Status = AppointmentStatus.Completed
        };

        await StudyAutoRegistration.EnsureAsync(fixture.Context, appointment, Guid.Empty);
        await fixture.Context.SaveChangesAsync();

        await StudyAutoRegistration.EnsureAsync(fixture.Context, appointment, Guid.Empty);
        await fixture.Context.SaveChangesAsync();

        (await fixture.Context.Studies.CountAsync(s => s.AppointmentId == appointment.Id)).Should().Be(1);
    }

    [Fact]
    public async Task Auto_registration_skips_non_service_or_non_completed_appointments()
    {
        var fixture = await CreateFixtureAsync();
        var patientId = await fixture.AddPatientAsync();

        var noService = new Appointment(Guid.NewGuid())
        {
            AgendaId = Guid.NewGuid(),
            PatientId = patientId,
            ServiceId = null,
            Status = AppointmentStatus.Completed
        };

        var notCompleted = new Appointment(Guid.NewGuid())
        {
            AgendaId = Guid.NewGuid(),
            PatientId = patientId,
            ServiceId = Guid.NewGuid(),
            Status = AppointmentStatus.BeingAttended
        };

        await StudyAutoRegistration.EnsureAsync(fixture.Context, noService, Guid.Empty);
        await StudyAutoRegistration.EnsureAsync(fixture.Context, notCompleted, Guid.Empty);
        await fixture.Context.SaveChangesAsync();

        (await fixture.Context.Studies.CountAsync()).Should().Be(0);
    }

    private static async Task<Fixture> CreateFixtureAsync()
    {
        var services = new ServiceCollection();
        services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase($"StudyLifecycle-{Guid.NewGuid():N}"));
        var provider = services.BuildServiceProvider();
        var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await context.Database.EnsureCreatedAsync();

        var storage = new InMemoryStorage();
        var currentUser = new TestCurrentUserService();
        return new Fixture(
            context,
            storage,
            new CreateStudy.Handler(context, storage, currentUser),
            new UpdateStudy.Handler(context, currentUser),
            new DeleteStudy.Handler(context, storage),
            new GetStudy.Handler(context));
    }

    private sealed class Fixture
    {
        public Fixture(
            AppDbContext context,
            InMemoryStorage storage,
            CreateStudy.Handler createStudy,
            UpdateStudy.Handler updateStudy,
            DeleteStudy.Handler deleteStudy,
            GetStudy.Handler getStudy)
        {
            Context = context;
            Storage = storage;
            CreateStudy = createStudy;
            UpdateStudy = updateStudy;
            DeleteStudy = deleteStudy;
            GetStudy = getStudy;
        }

        public AppDbContext Context { get; }
        public InMemoryStorage Storage { get; }
        public CreateStudy.Handler CreateStudy { get; }
        public UpdateStudy.Handler UpdateStudy { get; }
        public DeleteStudy.Handler DeleteStudy { get; }
        public GetStudy.Handler GetStudy { get; }

        public async Task<Guid> AddPatientAsync()
        {
            var now = DateTimeOffset.UtcNow;
            var patient = new Patient(Guid.NewGuid())
            {
                DocumentType = "DNI",
                DocumentNumber = Guid.NewGuid().ToString("N"),
                FirstName = "Paciente",
                LastName = "Prueba",
                BirthDate = now,
                Contact = new Contact { MobilePhone = "+54 9 11 0000-0000" },
                Address = new Address { Street = "C", Number = "1", City = "X", Province = "Y", PostalCode = "1000" },
                CreatedAt = now,
                CreatedBy = Guid.Empty,
                ModifiedAt = now,
                ModifiedBy = Guid.Empty
            };
            Context.Patients.Add(patient);
            await Context.SaveChangesAsync();
            return patient.Id;
        }

        public async Task<Guid> CreateStudyAsync(Guid patientId)
        {
            var result = await CreateStudy.HandleAsync(new CreateStudy.Command(
                patientId,
                "Estudio original",
                null,
                new DateTimeOffset(2025, 1, 10, 0, 0, 0, TimeSpan.Zero),
                StudyStatus.Pending,
                [new CreateStudy.FileInput("x.pdf", "application/pdf", SampleBytes.Length, new MemoryStream(SampleBytes))]));

            result.IsSuccess.Should().BeTrue();
            return result.Value;
        }

        public async Task<Guid> AddServiceAsync(string name)
        {
            var now = DateTimeOffset.UtcNow;
            var service = new Service(Guid.NewGuid())
            {
                AgendaId = Guid.NewGuid(),
                Name = name,
                CreatedAt = now,
                CreatedBy = Guid.Empty,
                ModifiedAt = now,
                ModifiedBy = Guid.Empty
            };
            Context.Services.Add(service);
            await Context.SaveChangesAsync();
            return service.Id;
        }
    }

    private sealed class InMemoryStorage : IStudyFileStorage
    {
        public Dictionary<string, byte[]> Saved { get; } = new();

        public Task SaveAsync(string relativePath, Stream content, CancellationToken cancellationToken = default)
        {
            using var ms = new MemoryStream();
            content.CopyTo(ms);
            Saved[relativePath] = ms.ToArray();
            return Task.CompletedTask;
        }

        public Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken = default) =>
            Task.FromResult<Stream>(new MemoryStream(Saved[relativePath]));

        public Task DeleteAsync(string relativePath, CancellationToken cancellationToken = default)
        {
            Saved.Remove(relativePath);
            return Task.CompletedTask;
        }
    }

    private sealed class TestCurrentUserService : ICurrentUserService
    {
        public Guid? UserId => Guid.Parse("00000000-0000-0000-0000-000000000001");
        public string? UserName => "tester";
        public Guid? ProfessionalId => null;
        public IReadOnlyList<string> Roles => ["Admin"];
    }
}
