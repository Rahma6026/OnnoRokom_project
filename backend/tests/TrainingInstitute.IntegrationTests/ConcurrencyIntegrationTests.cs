using System.Net;
using System.Net.Http.Json;
using TrainingInstitute.Application.DTOs;

namespace TrainingInstitute.IntegrationTests;

[Collection("PostgresIntegration")]
public sealed class ConcurrencyIntegrationTests(PostgresApiFactory factory)
{
    [Fact]
    public async Task ConcurrentPaymentsForSameStudent_PreventOverpayment_AndKeepSequentialReceipts()
    {
        await factory.ResetDatabaseAsync();
        var client = factory.CreateClient();

        var branch = (await (await client.PostAsJsonAsync("/branches", new CreateBranchRequest("Dhaka", null)))
            .Content.ReadFromJsonAsync<BranchDto>())!;
        var program = (await (await client.PostAsJsonAsync("/programs", new CreateProgramRequest(
            "Concurrency Batch", null, [new CourseInputItem("Course", 15000)])))
            .Content.ReadFromJsonAsync<ProgramDto>())!;
        var student = (await (await client.PostAsJsonAsync("/students", new CreateStudentAdmissionRequest(
            "Contention Student", "01766666666", branch.Id, program.Id, [program.Courses[0].Id], 0m)))
            .Content.ReadFromJsonAsync<StudentDetailDto>())!;

        // 10 cashiers try to pay 5,000 BDT simultaneously against 15,000 BDT payable
        var tasks = Enumerable.Range(0, 10).Select(async i =>
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, $"/students/{student.StudentId}/payments");
            req.Headers.Add("Idempotency-Key", $"concurrent-same-{i}");
            req.Content = JsonContent.Create(new CreatePaymentRequest(branch.Id, 5000, $"Cashier {i}"));
            return await client.SendAsync(req);
        });

        var responses = await Task.WhenAll(tasks);

        var createdResponses = responses.Where(r => r.StatusCode == HttpStatusCode.Created).ToList();
        var rejectedResponses = responses.Where(r => r.StatusCode == HttpStatusCode.UnprocessableEntity).ToList();

        Assert.Equal(3, createdResponses.Count);
        Assert.Equal(7, rejectedResponses.Count);

        var receipts = new List<string>();
        foreach (var resp in createdResponses)
        {
            var body = (await resp.Content.ReadFromJsonAsync<PaymentReceiptDto>())!;
            receipts.Add(body.ReceiptNumber);
        }

        receipts.Sort(StringComparer.Ordinal);
        Assert.Equal(["0010000001", "0010000002", "0010000003"], receipts);

        var finalStudent = (await client.GetFromJsonAsync<StudentDetailDto>($"/students/{student.StudentId}"))!;
        Assert.Equal(15000, finalStudent.NetPaid);
        Assert.Equal(0, finalStudent.OutstandingDue);
    }

    [Fact]
    public async Task DuplicateIdempotencyKey_ProcessesPaymentOnlyOnce()
    {
        await factory.ResetDatabaseAsync();
        var client = factory.CreateClient();

        var branch = (await (await client.PostAsJsonAsync("/branches", new CreateBranchRequest("Dhaka", null)))
            .Content.ReadFromJsonAsync<BranchDto>())!;
        var program = (await (await client.PostAsJsonAsync("/programs", new CreateProgramRequest(
            "Idempotency Batch", null, [new CourseInputItem("Course", 10000)])))
            .Content.ReadFromJsonAsync<ProgramDto>())!;
        var student = (await (await client.PostAsJsonAsync("/students", new CreateStudentAdmissionRequest(
            "Click Fast", "01777777777", branch.Id, program.Id, [program.Courses[0].Id], 0m)))
            .Content.ReadFromJsonAsync<StudentDetailDto>())!;

        const string sharedKey = "rapid-double-click-key-1";

        var tasks = Enumerable.Range(0, 5).Select(async _ =>
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, $"/students/{student.StudentId}/payments");
            req.Headers.Add("Idempotency-Key", sharedKey);
            req.Content = JsonContent.Create(new CreatePaymentRequest(branch.Id, 4000, "Double click"));
            return await client.SendAsync(req);
        });

        var responses = await Task.WhenAll(tasks);
        Assert.All(responses, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));

        var receiptNumbers = new HashSet<string>();
        foreach (var r in responses)
        {
            var dto = (await r.Content.ReadFromJsonAsync<PaymentReceiptDto>())!;
            receiptNumbers.Add(dto.ReceiptNumber);
        }

        Assert.Single(receiptNumbers);
        Assert.Contains("0010000001", receiptNumbers);

        var finalStudent = (await client.GetFromJsonAsync<StudentDetailDto>($"/students/{student.StudentId}"))!;
        Assert.Equal(4000, finalStudent.NetPaid);
        Assert.Equal(6000, finalStudent.OutstandingDue);
    }

    [Fact]
    public async Task ConcurrentReversalAttempts_AllowOnlyOneSuccessAndReturn409ForOthers()
    {
        await factory.ResetDatabaseAsync();
        var client = factory.CreateClient();

        var branch = (await (await client.PostAsJsonAsync("/branches", new CreateBranchRequest("Dhaka", null)))
            .Content.ReadFromJsonAsync<BranchDto>())!;
        var program = (await (await client.PostAsJsonAsync("/programs", new CreateProgramRequest(
            "Rev Batch", null, [new CourseInputItem("Course", 10000)])))
            .Content.ReadFromJsonAsync<ProgramDto>())!;
        var student = (await (await client.PostAsJsonAsync("/students", new CreateStudentAdmissionRequest(
            "Rev Student", "01788888888", branch.Id, program.Id, [program.Courses[0].Id], 0m)))
            .Content.ReadFromJsonAsync<StudentDetailDto>())!;

        var pay = (await (await client.PostAsJsonAsync($"/students/{student.StudentId}/payments",
            new CreatePaymentRequest(branch.Id, 5000, "Valid payment")))
            .Content.ReadFromJsonAsync<PaymentReceiptDto>())!;

        var tasks = Enumerable.Range(0, 8).Select(async i =>
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, $"/payments/{pay.PaymentId}/reversal");
            req.Headers.Add("Idempotency-Key", $"rev-race-{i}");
            req.Content = JsonContent.Create(new ReversePaymentRequest($"Race reversal {i}"));
            return await client.SendAsync(req);
        });

        var responses = await Task.WhenAll(tasks);
        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(7, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }
}
