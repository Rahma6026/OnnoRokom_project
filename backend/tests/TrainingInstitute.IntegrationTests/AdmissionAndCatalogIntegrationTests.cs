using System.Net;
using System.Net.Http.Json;
using TrainingInstitute.Application.DTOs;

namespace TrainingInstitute.IntegrationTests;

[Collection("PostgresIntegration")]
public sealed class AdmissionAndCatalogIntegrationTests(PostgresApiFactory factory)
{
    [Fact]
    public async Task CourseFeeUpdate_PreservesExistingAdmissions_AndAppliesOnlyToFutureAdmissions()
    {
        await factory.ResetDatabaseAsync();
        var client = factory.CreateClient();

        // 1. Create Branch
        var branchRes = await client.PostAsJsonAsync("/branches", new CreateBranchRequest("Dhaka Main", "Kawran Bazar"));
        Assert.Equal(HttpStatusCode.Created, branchRes.StatusCode);
        var branch = (await branchRes.Content.ReadFromJsonAsync<BranchDto>())!;
        Assert.Equal("001", branch.Code);

        // 2. Create Program with 3 courses (8,000 + 12,000 + 5,000 = 25,000 BDT)
        var progRes = await client.PostAsJsonAsync("/programs", new CreateProgramRequest(
            "Web Development - Spring 2027 Batch",
            "Full stack",
            [
                new CourseInputItem("Frontend Development", 8000),
                new CourseInputItem("Backend Development", 12000),
                new CourseInputItem("Database Management", 5000),
            ]));
        Assert.Equal(HttpStatusCode.Created, progRes.StatusCode);
        var program = (await progRes.Content.ReadFromJsonAsync<ProgramDto>())!;
        Assert.Equal(3, program.Courses.Count);

        // 3. Admit Student 1 with 15% discount => 25,000 - 3,750 = 21,250 BDT
        var s1Res = await client.PostAsJsonAsync("/students", new CreateStudentAdmissionRequest(
            "Student One",
            "01711111111",
            branch.Id,
            program.Id,
            program.Courses.Select(c => c.Id).ToList(),
            15m));
        Assert.Equal(HttpStatusCode.Created, s1Res.StatusCode);
        var student1 = (await s1Res.Content.ReadFromJsonAsync<StudentDetailDto>())!;
        Assert.Equal(25000, student1.TotalCourseFee);
        Assert.Equal(3750, student1.DiscountAmount);
        Assert.Equal(21250, student1.TotalPayable);
        Assert.Equal(21250, student1.OutstandingDue);

        // 4. Update Frontend course fee from 8,000 -> 10,000 BDT
        var frontendCourse = program.Courses.Single(c => c.Name == "Frontend Development");
        var patchRes = await client.PatchAsJsonAsync($"/courses/{frontendCourse.Id}", new UpdateCourseFeeRequest(10000));
        Assert.Equal(HttpStatusCode.OK, patchRes.StatusCode);

        // 5. Verify Student 1's historical snapshot is unchanged
        var s1Check = await client.GetFromJsonAsync<StudentDetailDto>($"/students/{student1.StudentId}");
        Assert.NotNull(s1Check);
        Assert.Equal(25000, s1Check.TotalCourseFee);
        Assert.Equal(21250, s1Check.TotalPayable);
        Assert.Equal(8000, s1Check.Courses.Single(c => c.CourseId == frontendCourse.Id).OriginalFee);

        // 6. Admit Student 2 with single updated course (no discount) => uses 10,000 BDT
        var s2Res = await client.PostAsJsonAsync("/students", new CreateStudentAdmissionRequest(
            "Student Two",
            "01722222222",
            branch.Id,
            program.Id,
            [frontendCourse.Id],
            0m));
        Assert.Equal(HttpStatusCode.Created, s2Res.StatusCode);
        var student2 = (await s2Res.Content.ReadFromJsonAsync<StudentDetailDto>())!;
        Assert.Equal(10000, student2.TotalPayable);
    }

    [Fact]
    public async Task InvalidDiscount_ReturnsBadRequest()
    {
        await factory.ResetDatabaseAsync();
        var client = factory.CreateClient();

        var branch = (await (await client.PostAsJsonAsync("/branches", new CreateBranchRequest("Dhaka", null)))
            .Content.ReadFromJsonAsync<BranchDto>())!;
        var program = (await (await client.PostAsJsonAsync("/programs", new CreateProgramRequest(
            "SE Batch", null, [new CourseInputItem("Core", 5000)])))
            .Content.ReadFromJsonAsync<ProgramDto>())!;

        var invalidRes = await client.PostAsJsonAsync("/students", new CreateStudentAdmissionRequest(
            "Bad Discount",
            "01733333333",
            branch.Id,
            program.Id,
            [program.Courses[0].Id],
            105m));

        Assert.Equal(HttpStatusCode.BadRequest, invalidRes.StatusCode);
    }
}
