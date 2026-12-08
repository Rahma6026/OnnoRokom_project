using Microsoft.EntityFrameworkCore;
using TrainingInstitute.Domain.Entities;

namespace TrainingInstitute.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<BranchReceiptSequence> BranchReceiptSequences => Set<BranchReceiptSequence>();
    public DbSet<TrainingProgram> Programs => Set<TrainingProgram>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<ProgramCourse> ProgramCourses => Set<ProgramCourse>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Admission> Admissions => Set<Admission>();
    public DbSet<AdmissionCourse> AdmissionCourses => Set<AdmissionCourse>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<PaymentReversal> PaymentReversals => Set<PaymentReversal>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Branch>(b =>
        {
            b.ToTable("branches", t =>
                t.HasCheckConstraint("ck_branches_code_digits", "code ~ '^[0-9]{3}$'"));
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnName("id").UseIdentityByDefaultColumn();
            b.Property(x => x.Code).HasColumnName("code").HasColumnType("char(3)").IsRequired();
            b.Property(x => x.Name).HasColumnName("name").HasMaxLength(150).IsRequired();
            b.Property(x => x.Address).HasColumnName("address").HasMaxLength(300);
            b.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();

            b.HasIndex(x => x.Code).IsUnique();
            b.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<BranchReceiptSequence>(b =>
        {
            b.ToTable("branch_receipt_sequences", t =>
                t.HasCheckConstraint("ck_branch_receipt_seq_range", "last_sequence >= 0 AND last_sequence <= 9999999"));
            b.HasKey(x => x.BranchId);
            b.Property(x => x.BranchId).HasColumnName("branch_id").ValueGeneratedNever();
            b.Property(x => x.LastSequence).HasColumnName("last_sequence").IsRequired();

            b.HasOne(x => x.Branch)
                .WithOne(x => x.ReceiptSequence)
                .HasForeignKey<BranchReceiptSequence>(x => x.BranchId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TrainingProgram>(b =>
        {
            b.ToTable("programs");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnName("id").UseIdentityByDefaultColumn();
            b.Property(x => x.Name).HasColumnName("name").HasMaxLength(200).IsRequired();
            b.Property(x => x.Description).HasColumnName("description").HasMaxLength(500);
            b.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();

            b.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<Course>(b =>
        {
            b.ToTable("courses", t =>
                t.HasCheckConstraint("ck_courses_current_fee_non_negative", "current_fee >= 0"));
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnName("id").UseIdentityByDefaultColumn();
            b.Property(x => x.Name).HasColumnName("name").HasMaxLength(200).IsRequired();
            b.Property(x => x.CurrentFee).HasColumnName("current_fee").IsRequired();
            b.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
            b.Property(x => x.UpdatedAt).HasColumnName("updated_at").IsRequired();
        });

        modelBuilder.Entity<ProgramCourse>(b =>
        {
            b.ToTable("program_courses");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnName("id").UseIdentityByDefaultColumn();
            b.Property(x => x.ProgramId).HasColumnName("program_id").IsRequired();
            b.Property(x => x.CourseId).HasColumnName("course_id").IsRequired();
            b.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();

            b.HasIndex(x => new { x.ProgramId, x.CourseId }).IsUnique();
            b.HasIndex(x => x.CourseId).IsUnique();

            b.HasOne(x => x.Program)
                .WithMany(x => x.ProgramCourses)
                .HasForeignKey(x => x.ProgramId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasOne(x => x.Course)
                .WithOne(x => x.ProgramCourse)
                .HasForeignKey<ProgramCourse>(x => x.CourseId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Student>(b =>
        {
            b.ToTable("students");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnName("id").UseIdentityByDefaultColumn();
            b.Property(x => x.Name).HasColumnName("name").HasMaxLength(150).IsRequired();
            b.Property(x => x.Mobile).HasColumnName("mobile").HasMaxLength(20).IsRequired();
            b.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();

            b.HasIndex(x => x.Name);
            b.HasIndex(x => x.Mobile);
        });

        modelBuilder.Entity<Admission>(b =>
        {
            b.ToTable("admissions", t =>
            {
                t.HasCheckConstraint("ck_admissions_discount_pct", "discount_percentage >= 0 AND discount_percentage <= 100");
                t.HasCheckConstraint("ck_admissions_total_fee", "total_course_fee >= 0");
                t.HasCheckConstraint("ck_admissions_discount_amt", "discount_amount >= 0 AND discount_amount <= total_course_fee");
                t.HasCheckConstraint("ck_admissions_payable_match", "total_payable = total_course_fee - discount_amount");
            });

            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnName("id").UseIdentityByDefaultColumn();
            b.Property(x => x.StudentId).HasColumnName("student_id").IsRequired();
            b.Property(x => x.BranchId).HasColumnName("branch_id").IsRequired();
            b.Property(x => x.ProgramId).HasColumnName("program_id").IsRequired();
            b.Property(x => x.TotalCourseFee).HasColumnName("total_course_fee").IsRequired();
            b.Property(x => x.DiscountPercentage).HasColumnName("discount_percentage").HasPrecision(5, 2).IsRequired();
            b.Property(x => x.DiscountAmount).HasColumnName("discount_amount").IsRequired();
            b.Property(x => x.TotalPayable).HasColumnName("total_payable").IsRequired();
            b.Property(x => x.AdmittedAt).HasColumnName("admitted_at").IsRequired();

            b.HasIndex(x => x.StudentId).IsUnique();
            b.HasIndex(x => new { x.BranchId, x.ProgramId });

            b.HasOne(x => x.Student)
                .WithOne(x => x.Admission)
                .HasForeignKey<Admission>(x => x.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasOne(x => x.Branch)
                .WithMany()
                .HasForeignKey(x => x.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasOne(x => x.Program)
                .WithMany()
                .HasForeignKey(x => x.ProgramId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AdmissionCourse>(b =>
        {
            b.ToTable("admission_courses", t =>
            {
                t.HasCheckConstraint("ck_admission_courses_fee", "original_fee >= 0");
                t.HasCheckConstraint("ck_admission_courses_discount", "allocated_discount >= 0 AND allocated_discount <= original_fee");
                t.HasCheckConstraint("ck_admission_courses_net", "net_payable = original_fee - allocated_discount");
            });

            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnName("id").UseIdentityByDefaultColumn();
            b.Property(x => x.AdmissionId).HasColumnName("admission_id").IsRequired();
            b.Property(x => x.CourseId).HasColumnName("course_id").IsRequired();
            b.Property(x => x.CourseNameSnapshot).HasColumnName("course_name_snapshot").HasMaxLength(200).IsRequired();
            b.Property(x => x.OriginalFee).HasColumnName("original_fee").IsRequired();
            b.Property(x => x.AllocatedDiscount).HasColumnName("allocated_discount").IsRequired();
            b.Property(x => x.NetPayable).HasColumnName("net_payable").IsRequired();

            b.HasIndex(x => new { x.AdmissionId, x.CourseId }).IsUnique();

            b.HasOne(x => x.Admission)
                .WithMany(x => x.AdmissionCourses)
                .HasForeignKey(x => x.AdmissionId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasOne(x => x.Course)
                .WithMany()
                .HasForeignKey(x => x.CourseId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Payment>(b =>
        {
            b.ToTable("payments", t =>
            {
                t.HasCheckConstraint("ck_payments_amount_positive", "amount > 0");
                t.HasCheckConstraint("ck_payments_receipt_10_digits", "receipt_number ~ '^[0-9]{10}$'");
            });

            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnName("id").UseIdentityByDefaultColumn();
            b.Property(x => x.AdmissionId).HasColumnName("admission_id").IsRequired();
            b.Property(x => x.BranchId).HasColumnName("branch_id").IsRequired();
            b.Property(x => x.ReceiptNumber).HasColumnName("receipt_number").HasColumnType("char(10)").IsRequired();
            b.Property(x => x.Amount).HasColumnName("amount").IsRequired();
            b.Property(x => x.Note).HasColumnName("note").HasMaxLength(500);
            b.Property(x => x.ReceivedAt).HasColumnName("received_at").IsRequired();

            b.HasIndex(x => x.ReceiptNumber).IsUnique();
            b.HasIndex(x => x.AdmissionId);
            b.HasIndex(x => new { x.BranchId, x.ReceivedAt });

            b.HasOne(x => x.Admission)
                .WithMany(x => x.Payments)
                .HasForeignKey(x => x.AdmissionId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasOne(x => x.Branch)
                .WithMany()
                .HasForeignKey(x => x.BranchId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PaymentReversal>(b =>
        {
            b.ToTable("payment_reversals", t =>
                t.HasCheckConstraint("ck_payment_reversals_reason_non_empty", "length(btrim(reason)) > 0"));

            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnName("id").UseIdentityByDefaultColumn();
            b.Property(x => x.PaymentId).HasColumnName("payment_id").IsRequired();
            b.Property(x => x.OriginalBranchId).HasColumnName("original_branch_id").IsRequired();
            b.Property(x => x.Reason).HasColumnName("reason").HasMaxLength(500).IsRequired();
            b.Property(x => x.ReversedAt).HasColumnName("reversed_at").IsRequired();

            b.HasIndex(x => x.PaymentId).IsUnique();
            b.HasIndex(x => new { x.OriginalBranchId, x.ReversedAt });

            b.HasOne(x => x.Payment)
                .WithOne(x => x.Reversal)
                .HasForeignKey<PaymentReversal>(x => x.PaymentId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasOne(x => x.OriginalBranch)
                .WithMany()
                .HasForeignKey(x => x.OriginalBranchId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<IdempotencyRecord>(b =>
        {
            b.ToTable("idempotency_records");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnName("id").UseIdentityByDefaultColumn();
            b.Property(x => x.IdempotencyKey).HasColumnName("idempotency_key").HasMaxLength(100).IsRequired();
            b.Property(x => x.Operation).HasColumnName("operation").HasMaxLength(50).IsRequired();
            b.Property(x => x.ResourceId).HasColumnName("resource_id").IsRequired();
            b.Property(x => x.RequestHash).HasColumnName("request_hash").HasColumnType("char(64)").IsRequired();
            b.Property(x => x.ResponseStatusCode).HasColumnName("response_status_code").IsRequired();
            b.Property(x => x.ResponseBody).HasColumnName("response_body").HasColumnType("jsonb").IsRequired();
            b.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();

            b.HasIndex(x => new { x.IdempotencyKey, x.Operation, x.ResourceId }).IsUnique();
        });
    }
}
