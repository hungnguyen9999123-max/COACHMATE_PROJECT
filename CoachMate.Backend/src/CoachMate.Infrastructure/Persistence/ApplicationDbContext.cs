using Microsoft.EntityFrameworkCore;

namespace CoachMate.Infrastructure.Persistence;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<CancellationPolicy> CancellationPolicies => Set<CancellationPolicy>();
    public DbSet<CoachApplication> CoachApplications => Set<CoachApplication>();
    public DbSet<CoachProSubscription> CoachProSubscriptions => Set<CoachProSubscription>();
    public DbSet<CoachProfile> CoachProfiles => Set<CoachProfile>();
    public DbSet<CommissionRule> CommissionRules => Set<CommissionRule>();
    public DbSet<CourseEnrollment> CourseEnrollments => Set<CourseEnrollment>();
    public DbSet<CourseReview> CourseReviews => Set<CourseReview>();
    public DbSet<CourseSession> CourseSessions => Set<CourseSession>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Court> Courts => Set<Court>();
    public DbSet<FinancialTransaction> FinancialTransactions => Set<FinancialTransaction>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();
    public DbSet<MatchSet> MatchSets => Set<MatchSet>();
    public DbSet<Match> Matches => Set<Match>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<OrganizerProfile> OrganizerProfiles => Set<OrganizerProfile>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();
    public DbSet<PaymentWebhookEvent> PaymentWebhookEvents => Set<PaymentWebhookEvent>();
    public DbSet<Payout> Payouts => Set<Payout>();
    public DbSet<Referee> Referees => Set<Referee>();
    public DbSet<RefreshSession> RefreshSessions => Set<RefreshSession>();
    public DbSet<Refund> Refunds => Set<Refund>();
    public DbSet<ScoringRule> ScoringRules => Set<ScoringRule>();
    public DbSet<StudentProfile> StudentProfiles => Set<StudentProfile>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();
    public DbSet<TournamentCategory> TournamentCategories => Set<TournamentCategory>();
    public DbSet<TournamentRegistrationMember> TournamentRegistrationMembers => Set<TournamentRegistrationMember>();
    public DbSet<TournamentRegistration> TournamentRegistrations => Set<TournamentRegistration>();
    public DbSet<Tournament> Tournaments => Set<Tournament>();
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        CoachMateDatabaseModel.Configure(modelBuilder);
        base.OnModelCreating(modelBuilder);
    }
}
