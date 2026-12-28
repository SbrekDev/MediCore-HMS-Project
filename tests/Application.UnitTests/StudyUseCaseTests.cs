using FluentAssertions;
using MediCore.Application.Abstractions;
using MediCore.Application.Studies;
using MediCore.Domain.Entities;
using MediCore.Domain.Enums;
using MediCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MediCore.Application.UnitTests;

public class StudyUseCaseTests
{
    private static readonly byte[] SampleBytes = new byte[] { 1, 2, 3, 4, 5 };

    [Fact]
    public async Task Create_study_persists_metadata_and_file_bytes()
    {
        var fixture = await CreateFixtureAsync();
        var patientId = await fixture.AddPatientAsync();

        var result = await fixture.CreateStudy.HandleAsync(new CreateStudy.Command(
            patientId,
            "Radiografía de tórax",
            "Control anual",
            new DateTimeOffset(2025, 1, 10, 0, 0, 0, TimeSpan.Zero),
            StudyStatus.Pending,
            [new CreateStudy.FileInput("torax.pdf", "application/pdf", SampleBytes.Length, new MemoryStream(SampleBytes))]));

        result.IsSuccess.Should().BeTrue();

        var study = await fixture.Context.Studies
            .Include(s => s.Files)
            .SingleAsync(s => s.Id == result.Value);

        study.PatientId.Should().Be(patientId);
        study.Title.Should().Be("Radiografía de tórax");
        study.Files.Should().HaveCount(1);
        study.Files.Single().FileName.Should().Be("torax.pdf");
        study.Files.Single().ContentType.Should().Be("application/pdf");
        study.Files.Single().SizeBytes.Should().Be(SampleBytes.Length);

        fixture.Storage.Saved.Should().ContainSingle();
        fixture.Storage.Saved.Single().Value.Should().Equal(SampleBytes);
    }

    [Fact]
    public async Task Create_study_rejects_an_unknown_patient()
    {
        var fixture = await CreateFixtureAsync();

        var result = await fixture.CreateStudy.HandleAsync(ValidCommand(Guid.NewGuid()));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Study.PatientNotFound");
    }

    [Theory]
    [InlineData("", "Study.TitleRequired")]
    [InlineData("application/octet-stream", "Study.FileTypeNotAllowed")]
    public async Task Create_study_rejects_invalid_input(string invalid, string expectedCode)
    {
        var fixture = await CreateFixtureAsync();
        var patientId = await fixture.AddPatientAsync();

        var title = invalid == "" ? invalid : "Título";
        var contentType = invalid == "application/octet-stream" ? invalid : "application/pdf";

        var result = await fixture.CreateStudy.HandleAsync(new CreateStudy.Command(
            patientId,
            title,
            null,
            new DateTimeOffset(2025, 1, 10, 0, 0, 0, TimeSpan.Zero),
            StudyStatus.Pending,
            [new CreateStudy.FileInput("x.pdf", contentType, 5, new MemoryStream(SampleBytes))]));

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be(expectedCode);
    }

    [Fact]
    public async Task Add_files_appends_to_an_existing_study()
    {
        var fixture = await CreateFixtureAsync();
        var patientId = await fixture.AddPatientAsync();

        var create = await fixture.CreateStudy.HandleAsync(new CreateStudy.Command(
            patientId,
            "Ecografía abdominal",
            null,
            new DateTimeOffset(2025, 1, 11, 0, 0, 0, TimeSpan.Zero),
            StudyStatus.Pending,
            [new CreateStudy.FileInput("imagen1.png", "image/png", 5, new MemoryStream(SampleBytes))]));
        create.IsSuccess.Should().BeTrue();

        var add = await fixture.AddStudyFiles.HandleAsync(new AddStudyFiles.Command(
            create.Value,
            [new CreateStudy.FileInput("informe.pdf", "application/pdf", 5, new MemoryStream(SampleBytes))]));

        add.IsSuccess.Should().BeTrue();

        var study = await fixture.Context.Studies
            .Include(s => s.Files)
            .SingleAsync(s => s.Id == create.Value);
        study.Files.Should().HaveCount(2);
    }

    [Fact]
    public async Task List_studies_returns_newest_first_with_files()
    {
        var fixture = await CreateFixtureAsync();
        var patientId = await fixture.AddPatientAsync();

        await fixture.CreateStudy.HandleAsync(new CreateStudy.Command(
            patientId,
            "Estudio viejo",
            null,
            new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero),
            StudyStatus.Completed,
            [new CreateStudy.FileInput("viejo.pdf", "application/pdf", 5, new MemoryStream(SampleBytes))]));

        await fixture.CreateStudy.HandleAsync(new CreateStudy.Command(
            patientId,
            "Estudio nuevo",
            null,
            new DateTimeOffset(2025, 1, 20, 0, 0, 0, TimeSpan.Zero),
            StudyStatus.Pending,
            [new CreateStudy.FileInput("nuevo.pdf", "application/pdf", 5, new MemoryStream(SampleBytes))]));

        var studies = await fixture.ListStudies.HandleAsync(patientId);

        studies.Should().HaveCount(2);
        studies[0].Title.Should().Be("Estudio nuevo");
        studies[0].Files.Should().HaveCount(1);
        studies[1].Title.Should().Be("Estudio viejo");
    }

    [Fact]
    public async Task Get_study_file_returns_metadata_for_the_owning_study()
    {
        var fixture = await CreateFixtureAsync();
        var patientId = await fixture.AddPatientAsync();

        var create = await fixture.CreateStudy.HandleAsync(new CreateStudy.Command(
            patientId,
            "Tomografía",
            null,
            new DateTimeOffset(2025, 1, 12, 0, 0, 0, TimeSpan.Zero),
            StudyStatus.Pending,
            [new CreateStudy.FileInput("tac.pdf", "application/pdf", 5, new MemoryStream(SampleBytes))]));

        var study = await fixture.Context.Studies
            .Include(s => s.Files)
            .AsNoTracking()
            .SingleAsync(s => s.Id == create.Value);
        var file = study.Files.Single();

        var result = await fixture.GetStudyFile.HandleAsync(create.Value, file.Id);

        result.IsSuccess.Should().BeTrue();
        result.Value.FileName.Should().Be("tac.pdf");
        result.Value.ContentType.Should().Be("application/pdf");
    }

    [Fact]
    public async Task Get_study_file_rejects_a_file_from_another_study()
    {
        var fixture = await CreateFixtureAsync();
        var patientId = await fixture.AddPatientAsync();

        var create = await fixture.CreateStudy.HandleAsync(new CreateStudy.Command(
            patientId,
            "Tomografía",
            null,
            new DateTimeOffset(2025, 1, 12, 0, 0, 0, TimeSpan.Zero),
            StudyStatus.Pending,
            [new CreateStudy.FileInput("tac.pdf", "application/pdf", 5, new MemoryStream(SampleBytes))]));

        var result = await fixture.GetStudyFile.HandleAsync(create.Value, Guid.NewGuid());

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("StudyFile.NotFound");
    }

    private static CreateStudy.Command ValidCommand(Guid patientId) => new(
        patientId,
        "Título",
        null,
        new DateTimeOffset(2025, 1, 10, 0, 0, 0, TimeSpan.Zero),
        StudyStatus.Pending,
        [new CreateStudy.FileInput("x.pdf", "application/pdf", 5, new MemoryStream(SampleBytes))]);

    private static async Task<Fixture> CreateFixtureAsync()
    {
        var services = new ServiceCollection();
        services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase($"Studies-{Guid.NewGuid():N}"));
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
            new AddStudyFiles.Handler(context, storage, currentUser),
            new ListStudies.Handler(context),
            new GetStudyFile.Handler(context));
    }

    private sealed class Fixture
    {
        public Fixture(
            AppDbContext context,
            InMemoryStorage storage,
            CreateStudy.Handler createStudy,
            AddStudyFiles.Handler addStudyFiles,
            ListStudies.Handler listStudies,
            GetStudyFile.Handler getStudyFile)
        {
            Context = context;
            Storage = storage;
            CreateStudy = createStudy;
            AddStudyFiles = addStudyFiles;
            ListStudies = listStudies;
            GetStudyFile = getStudyFile;
        }

        public AppDbContext Context { get; }
        public InMemoryStorage Storage { get; }
        public CreateStudy.Handler CreateStudy { get; }
        public AddStudyFiles.Handler AddStudyFiles { get; }
        public ListStudies.Handler ListStudies { get; }
        public GetStudyFile.Handler GetStudyFile { get; }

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
