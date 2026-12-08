using System.Net;
using System.Net.Http.Json;
using TrainingInstitute.Application.DTOs;

namespace TrainingInstitute.IntegrationTests;

[Collection("PostgresIntegration")]
public sealed class PaymentReversalReportIntegrationTests(PostgresApiFactory factory)
{
    [Fact]
    public async Task Payments_Reversals_NoSkippedReceiptsOn422_CrossBranchReports_AndBranchDues()
    {
        await factory.ResetDatabaseAsync();
        var client = factory.CreateClient();

        // Setup 2 branches & 1 program
        var b1 = (await (await client.PostAsJsonAsync("/branches", new CreateBranchRequest("Dhaka", null)))
            .Content.ReadFromJsonAsync<BranchDto>())!;
        var b2 = (await (await client.PostAsJsonAsync("/branches", new CreateBranchRequest("Chattogram", null)))
            .Content.ReadFromJsonAsync<BranchDto>())!;

        var prog = (await (await client.PostAsJsonAsync("/programs", new CreateProgramRequest(
            "SE Summer 2027", null, [new CourseInputItem("Backend", 21250)])))
            .Content.ReadFromJsonAsync<ProgramDto>())!;

        // Admit student at Dhaka (b1), payable 21,250 BDT
        var student = (await (await client.PostAsJsonAsync("/students", new CreateStudentAdmissionRequest(
            "Arif", "01744444444", b1.Id, prog.Id, [prog.Courses[0].Id], 0m)))
            .Content.ReadFromJsonAsync<StudentDetailDto>())!;

        // 1. Excess payment -> 422, must NOT consume receipt number 0010000001
        var excessRes = await client.PostAsJsonAsync($"/students/{student.StudentId}/payments",
            new CreatePaymentRequest(b1.Id, 25000, "Too much"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, excessRes.StatusCode);

        // 2. Valid payment 1 at Dhaka (5,000) -> MUST get 0010000001 (no gap!)
        var p1Res = await client.PostAsJsonAsync($"/students/{student.StudentId}/payments",
            new CreatePaymentRequest(b1.Id, 5000, "1st installment"));
        Assert.Equal(HttpStatusCode.Created, p1Res.StatusCode);
        var p1 = (await p1Res.Content.ReadFromJsonAsync<PaymentReceiptDto>())!;
        Assert.Equal("0010000001", p1.ReceiptNumber);
        Assert.Equal(16250, p1.RemainingDue);

        // 3. Payment 2 at Chattogram (b2) on Dhaka student (10,000) -> receipt 0020000001
        var p2Res = await client.PostAsJsonAsync($"/students/{student.StudentId}/payments",
            new CreatePaymentRequest(b2.Id, 10000, "Paid at Chattogram counter"));
        Assert.Equal(HttpStatusCode.Created, p2Res.StatusCode);
        var p2 = (await p2Res.Content.ReadFromJsonAsync<PaymentReceiptDto>())!;
        Assert.Equal("0020000001", p2.ReceiptNumber);
        Assert.Equal(6250, p2.RemainingDue);

        // 4. Reverse p2 -> restores due to 16,250; reversal belongs to original branch (b2)
        var revRes = await client.PostAsJsonAsync($"/payments/{p2.PaymentId}/reversal",
            new ReversePaymentRequest("Incorrect entry"));
        Assert.Equal(HttpStatusCode.Created, revRes.StatusCode);
        var rev = (await revRes.Content.ReadFromJsonAsync<PaymentReversalResponseDto>())!;
        Assert.Equal(b2.Id, rev.OriginalBranchId);
        Assert.Equal(16250, rev.UpdatedOutstandingDue);

        // 5. Duplicate reversal -> 409 Conflict
        var dupRevRes = await client.PostAsJsonAsync($"/payments/{p2.PaymentId}/reversal",
            new ReversePaymentRequest("Second try"));
        Assert.Equal(HttpStatusCode.Conflict, dupRevRes.StatusCode);

        // 6. Verify Daily Collection Reports for Dhaka (b1) and Chattogram (b2)
        string todayDhaka = DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(6)).DateTime)
            .ToString("yyyy-MM-dd");

        var b1Col = (await client.GetFromJsonAsync<DailyCollectionReportDto>($"/branches/{b1.Id}/collections?date={todayDhaka}"))!;
        Assert.Equal(5000, b1Col.TotalCollected);
        Assert.Equal(0, b1Col.TotalReversed);
        Assert.Equal(5000, b1Col.NetCollection);

        var b2Col = (await client.GetFromJsonAsync<DailyCollectionReportDto>($"/branches/{b2.Id}/collections?date={todayDhaka}"))!;
        Assert.Equal(10000, b2Col.TotalCollected);
        Assert.Equal(10000, b2Col.TotalReversed);
        Assert.Equal(0, b2Col.NetCollection);

        // 7. Verify Branch Due Report (Bonus 1): student belongs to b1 (admitted branch), due = 16,250
        var b1Dues = (await client.GetFromJsonAsync<BranchDueReportDto>($"/branches/{b1.Id}/dues"))!;
        Assert.Equal(16250, b1Dues.TotalDue);
        Assert.Single(b1Dues.Programs);
        Assert.Equal(16250, b1Dues.Programs[0].Students[0].Due);

        var b2Dues = (await client.GetFromJsonAsync<BranchDueReportDto>($"/branches/{b2.Id}/dues"))!;
        Assert.Equal(0, b2Dues.TotalDue);
        Assert.Empty(b2Dues.Programs);
    }

    [Fact]
    public async Task BangladeshTimezoneBoundaries_GroupPaymentsByDhakaCalendarDate()
    {
        await factory.ResetDatabaseAsync();
        var client = factory.CreateClient();

        var b1 = (await (await client.PostAsJsonAsync("/branches", new CreateBranchRequest("Dhaka", null)))
            .Content.ReadFromJsonAsync<BranchDto>())!;
        var prog = (await (await client.PostAsJsonAsync("/programs", new CreateProgramRequest(
            "TZ Batch", null, [new CourseInputItem("Course", 10000)])))
            .Content.ReadFromJsonAsync<ProgramDto>())!;
        var student = (await (await client.PostAsJsonAsync("/students", new CreateStudentAdmissionRequest(
            "TZ Student", "01755555555", b1.Id, prog.Id, [prog.Courses[0].Id], 0m)))
            .Content.ReadFromJsonAsync<StudentDetailDto>())!;

        // 2026-03-14 17:59:59 UTC == 2026-03-14 23:59:59 Asia/Dhaka -> belongs to 2026-03-14
        var p1 = await client.PostAsJsonAsync($"/students/{student.StudentId}/payments",
            new CreatePaymentRequest(b1.Id, 2000, "Before Dhaka midnight",
                new DateTimeOffset(2026, 3, 14, 17, 59, 59, TimeSpan.Zero)));
        Assert.Equal(HttpStatusCode.Created, p1.StatusCode);

        // 2026-03-14 18:00:00 UTC == 2026-03-15 00:00:00 Asia/Dhaka -> belongs to 2026-03-15
        var p2 = await client.PostAsJsonAsync($"/students/{student.StudentId}/payments",
            new CreatePaymentRequest(b1.Id, 3000, "After Dhaka midnight",
                new DateTimeOffset(2026, 3, 14, 18, 0, 0, TimeSpan.Zero)));
        Assert.Equal(HttpStatusCode.Created, p2.StatusCode);

        var day14 = (await client.GetFromJsonAsync<DailyCollectionReportDto>($"/branches/{b1.Id}/collections?date=2026-03-14"))!;
        Assert.Equal(2000, day14.TotalCollected);
        Assert.Equal(1, day14.PaymentCount);

        var day15 = (await client.GetFromJsonAsync<DailyCollectionReportDto>($"/branches/{b1.Id}/collections?date=2026-03-15"))!;
        Assert.Equal(3000, day15.TotalCollected);
        Assert.Equal(1, day15.PaymentCount);
    }
}
