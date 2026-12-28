using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using MediCore.Api.IntegrationTests.Infrastructure;

namespace MediCore.Api.IntegrationTests;

public class StudyEndpointTests : IntegrationTestBase
{
    [Theory]
    [InlineData("reception-studies@ceibos.demo", "Receptionist", HttpStatusCode.Forbidden)]
    [InlineData("admin-studies@ceibos.demo", "Admin", HttpStatusCode.OK)]
    [InlineData("professional-studies@ceibos.demo", "Professional", HttpStatusCode.OK)]
    [InlineData("technician-studies@ceibos.demo", "Technician", HttpStatusCode.OK)]
    public async Task List_studies_enforces_the_clinical_records_policy(
        string email,
        string role,
        HttpStatusCode expectedStatus)
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for study endpoint tests");

        var client = Factory.CreateClient();
        await SeedUserAsync(email, "TestPass123!", role);
        var token = await LoginAsync(client, email, "TestPass123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.GetAsync($"/api/studies?patientId={Guid.NewGuid()}");

        response.StatusCode.Should().Be(expectedStatus);
    }

    [Fact]
    public async Task Create_list_and_download_a_study_file()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for study endpoint tests");

        var client = Factory.CreateClient();
        await SeedUserAsync("admin-rt-studies@ceibos.demo", "TestPass123!", "Admin");
        var token = await LoginAsync(client, "admin-rt-studies@ceibos.demo", "TestPass123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var patientId = await CreatePatientAsync(client);

        var bytes = Encoding.UTF8.GetBytes("%PDF-1.4 fake content");
        using var content = new MultipartFormDataContent();
        content.Add(new StringContent(patientId.ToString()), "patientId");
        content.Add(new StringContent("Radiografía de tórax"), "title");
        content.Add(new StringContent(DateTimeOffset.UtcNow.ToString("O")), "studyDate");

        var fileContent = new ByteArrayContent(bytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        content.Add(fileContent, "files", "torax.pdf");

        var create = await client.PostAsync("/api/studies", content);
        create.StatusCode.Should().Be(HttpStatusCode.Created);

        using var createJson = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        var studyId = createJson.RootElement.GetProperty("studyId").GetGuid();

        var list = await client.GetAsync($"/api/studies?patientId={patientId}");
        list.StatusCode.Should().Be(HttpStatusCode.OK);

        using var listJson = JsonDocument.Parse(await list.Content.ReadAsStringAsync());
        var studies = listJson.RootElement.EnumerateArray().ToList();
        studies.Should().HaveCount(1);
        studies[0].GetProperty("title").GetString().Should().Be("Radiografía de tórax");

        var fileId = studies[0].GetProperty("files")[0].GetProperty("id").GetGuid();

        var download = await client.GetAsync($"/api/studies/{studyId}/files/{fileId}");
        download.StatusCode.Should().Be(HttpStatusCode.OK);
        download.Content.Headers.ContentType!.MediaType.Should().Be("application/pdf");
        (await download.Content.ReadAsByteArrayAsync()).Should().Equal(bytes);
    }

    [Fact]
    public async Task Create_study_for_an_unknown_patient_returns_not_found()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for study endpoint tests");

        var client = Factory.CreateClient();
        await SeedUserAsync("admin-unknown-studies@ceibos.demo", "TestPass123!", "Admin");
        var token = await LoginAsync(client, "admin-unknown-studies@ceibos.demo", "TestPass123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var content = new MultipartFormDataContent();
        content.Add(new StringContent(Guid.NewGuid().ToString()), "patientId");
        content.Add(new StringContent("Título"), "title");
        content.Add(new StringContent(DateTimeOffset.UtcNow.ToString("O")), "studyDate");

        var fileContent = new ByteArrayContent(Encoding.UTF8.GetBytes("%PDF-1.4"));
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        content.Add(fileContent, "files", "x.pdf");

        var response = await client.PostAsync("/api/studies", content);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Create_study_with_a_disallowed_content_type_is_rejected()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for study endpoint tests");

        var client = Factory.CreateClient();
        await SeedUserAsync("admin-badtype-studies@ceibos.demo", "TestPass123!", "Admin");
        var token = await LoginAsync(client, "admin-badtype-studies@ceibos.demo", "TestPass123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var patientId = await CreatePatientAsync(client);

        using var content = new MultipartFormDataContent();
        content.Add(new StringContent(patientId.ToString()), "patientId");
        content.Add(new StringContent("Título"), "title");
        content.Add(new StringContent(DateTimeOffset.UtcNow.ToString("O")), "studyDate");

        var fileContent = new ByteArrayContent(Encoding.UTF8.GetBytes("malware"));
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        content.Add(fileContent, "files", "evil.bin");

        var response = await client.PostAsync("/api/studies", content);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Edit_study_updates_metadata()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for study endpoint tests");

        var client = Factory.CreateClient();
        await SeedUserAsync("admin-edit@ceibos.demo", "TestPass123!", "Admin");
        var token = await LoginAsync(client, "admin-edit@ceibos.demo", "TestPass123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var patientId = await CreatePatientAsync(client);
        var studyId = await CreateStudyWithFileAsync(client, patientId, "torax.pdf");

        var update = await client.PutAsJsonAsync($"/api/studies/{studyId}", new
        {
            title = "Título corregido",
            description = (string?)null,
            studyDate = DateTimeOffset.UtcNow,
            status = 1
        });
        update.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var list = await client.GetAsync($"/api/studies?patientId={patientId}");
        using var json = JsonDocument.Parse(await list.Content.ReadAsStringAsync());
        var study = json.RootElement.EnumerateArray().Single();
        study.GetProperty("title").GetString().Should().Be("Título corregido");
        study.GetProperty("status").GetInt32().Should().Be(1);
    }

    [Theory]
    [InlineData("reception-del@ceibos.demo", "Receptionist", HttpStatusCode.Forbidden)]
    [InlineData("professional-del@ceibos.demo", "Professional", HttpStatusCode.Forbidden)]
    [InlineData("technician-del@ceibos.demo", "Technician", HttpStatusCode.Forbidden)]
    public async Task Delete_study_is_admin_only(
        string email,
        string role,
        HttpStatusCode expectedStatus)
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for study endpoint tests");

        var client = Factory.CreateClient();
        await SeedUserAsync(email, "TestPass123!", role);
        var token = await LoginAsync(client, email, "TestPass123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.DeleteAsync($"/api/studies/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(expectedStatus);
    }

    [Fact]
    public async Task Delete_study_removes_it()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for study endpoint tests");

        var client = Factory.CreateClient();
        await SeedUserAsync("admin-del2@ceibos.demo", "TestPass123!", "Admin");
        var token = await LoginAsync(client, "admin-del2@ceibos.demo", "TestPass123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var patientId = await CreatePatientAsync(client);
        var studyId = await CreateStudyWithFileAsync(client, patientId, "torax.pdf");

        var delete = await client.DeleteAsync($"/api/studies/{studyId}");
        delete.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var list = await client.GetAsync($"/api/studies?patientId={patientId}");
        using var json = JsonDocument.Parse(await list.Content.ReadAsStringAsync());
        json.RootElement.EnumerateArray().Should().BeEmpty();
    }

    [Fact]
    public async Task Get_study_by_id_returns_details()
    {
        Skip.IfNot(ContainerAvailable, "SQL Server container is required for study endpoint tests");

        var client = Factory.CreateClient();
        await SeedUserAsync("admin-get@ceibos.demo", "TestPass123!", "Admin");
        var token = await LoginAsync(client, "admin-get@ceibos.demo", "TestPass123!");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var patientId = await CreatePatientAsync(client);
        var studyId = await CreateStudyWithFileAsync(client, patientId, "torax.pdf");

        var get = await client.GetAsync($"/api/studies/{studyId}");
        get.StatusCode.Should().Be(HttpStatusCode.OK);

        using var json = JsonDocument.Parse(await get.Content.ReadAsStringAsync());
        json.RootElement.GetProperty("title").GetString().Should().Be("Estudio");
        json.RootElement.GetProperty("files").GetArrayLength().Should().Be(1);
    }

    private async Task<Guid> CreateStudyWithFileAsync(HttpClient client, Guid patientId, string fileName)
    {
        var bytes = Encoding.UTF8.GetBytes("%PDF-1.4 fake content");
        using var content = new MultipartFormDataContent();
        content.Add(new StringContent(patientId.ToString()), "patientId");
        content.Add(new StringContent("Estudio"), "title");
        content.Add(new StringContent(DateTimeOffset.UtcNow.ToString("O")), "studyDate");

        var fileContent = new ByteArrayContent(bytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        content.Add(fileContent, "files", fileName);

        var response = await client.PostAsync("/api/studies", content);
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("studyId").GetGuid();
    }

    private async Task<Guid> CreatePatientAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/patients", new
        {
            documentType = "DNI",
            documentNumber = Guid.NewGuid().ToString("N")[..12],
            firstName = "Estudio",
            lastName = "Paciente",
            birthDate = new DateTimeOffset(1990, 1, 1, 0, 0, 0, TimeSpan.Zero),
            contact = new
            {
                mobilePhone = "+54 9 11 5555-5555",
                landlinePhone = (string?)null,
                email = (string?)null
            },
            address = new
            {
                street = "Calle",
                number = "1",
                city = "Ciudad",
                province = "Provincia",
                postalCode = "1000"
            }
        });
        response.EnsureSuccessStatusCode();

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("patientId").GetGuid();
    }
}
