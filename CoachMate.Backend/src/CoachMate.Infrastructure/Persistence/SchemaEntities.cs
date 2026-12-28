namespace CoachMate.Infrastructure.Persistence;

public sealed class AuditLog
{
    public Guid Id { get; set; }
    public Guid? ActorUserId { get; set; }
    public Guid? ActorIdSnapshot { get; set; }
    public string Action { get; set; } = string.Empty;
    public string ResourceType { get; set; } = string.Empty;
    public Guid? ResourceId { get; set; }
    public DateTime OccurredAt { get; set; }
    public Guid CorrelationId { get; set; }
    public string Metadata { get; set; } = string.Empty;
}

public sealed class CancellationPolicy
{
    public Guid Id { get; set; }
    public string ProductType { get; set; } = string.Empty;
    public int VersionNo { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Rules { get; set; } = string.Empty;
    public DateTime EffectiveFrom { get; set; }
    public DateTime? EffectiveUntil { get; set; }
    public Guid CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class CoachApplication
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Bio { get; set; } = string.Empty;
    public string Area { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public Guid? ReviewedByUserId { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? RejectionReason { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public int RowVersion { get; set; }
    public Guid? PendingUserId { get; set; }
}

public sealed class CoachProSubscription
{
    public Guid Id { get; set; }
    public Guid CoachUserId { get; set; }
    public string Status { get; set; } = string.Empty;
    public long PriceVndSnapshot { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public int RowVersion { get; set; }
}

public sealed class CoachProfile
{
    public Guid UserId { get; set; }
    public string Bio { get; set; } = string.Empty;
    public string Area { get; set; } = string.Empty;
    public string SpecialtyCodes { get; set; } = string.Empty;
    public string? AvatarObjectKey { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public int RowVersion { get; set; }
}

public sealed class CommissionRule
{
    public Guid Id { get; set; }
    public string ProductType { get; set; } = string.Empty;
    public string ScopeKey { get; set; } = string.Empty;
    public int RateBps { get; set; }
    public DateTime EffectiveFrom { get; set; }
    public DateTime? EffectiveUntil { get; set; }
    public int VersionNo { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class CourseEnrollment
{
    public Guid Id { get; set; }
    public Guid CourseId { get; set; }
    public Guid StudentUserId { get; set; }
    public string Status { get; set; } = string.Empty;
    public long PriceVndSnapshot { get; set; }
    public Guid CommissionRuleId { get; set; }
    public int CommissionRateBpsSnapshot { get; set; }
    public long CommissionVndSnapshot { get; set; }
    public long PaymentFeeVndSnapshot { get; set; }
    public Guid CancellationPolicyId { get; set; }
    public string CancellationPolicySnapshot { get; set; } = string.Empty;
    public DateTime? HoldExpiresAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public int RowVersion { get; set; }
    public Guid? ActiveCourseId { get; set; }
    public Guid? ActiveStudentUserId { get; set; }
}

public sealed class CourseReview
{
    public Guid Id { get; set; }
    public Guid EnrollmentId { get; set; }
    public short Rating { get; set; }
    public string? ReviewText { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class CourseSession
{
    public Guid Id { get; set; }
    public Guid CourseId { get; set; }
    public int SequenceNo { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public string TimeZoneId { get; set; } = string.Empty;
    public string VenueName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class Course
{
    public Guid Id { get; set; }
    public Guid CoachUserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? Content { get; set; }
    public string? Objectives { get; set; }
    public string? Requirements { get; set; }
    public string CourseType { get; set; } = string.Empty;
    public string SkillLevel { get; set; } = string.Empty;
    public string VenueName { get; set; } = string.Empty;
    public string Area { get; set; } = string.Empty;
    public string TimeZoneId { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public int SessionCount { get; set; }
    public int SessionMinutes { get; set; }
    public int MinStudents { get; set; }
    public int MaxStudents { get; set; }
    public long TotalFeeVnd { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? CoverObjectKey { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public int RowVersion { get; set; }
}

public sealed class Court
{
    public Guid Id { get; set; }
    public Guid TournamentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string VenueName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class FinancialTransaction
{
    public Guid Id { get; set; }
    public Guid? PaymentTransactionId { get; set; }
    public Guid? RefundId { get; set; }
    public Guid? PayoutId { get; set; }
    public string EntryType { get; set; } = string.Empty;
    public string Direction { get; set; } = string.Empty;
    public long AmountVnd { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public DateTime OccurredAt { get; set; }
    public Guid CorrelationId { get; set; }
    public string? Description { get; set; }
}

public sealed class IdempotencyRecord
{
    public Guid Id { get; set; }
    public Guid ActorUserId { get; set; }
    public string Operation { get; set; } = string.Empty;
    public string IdempotencyKey { get; set; } = string.Empty;
    public byte[] RequestHash { get; set; } = Array.Empty<byte>();
    public string Status { get; set; } = string.Empty;
    public short? ResponseStatus { get; set; }
    public string? ResponseSnapshot { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
}

public sealed class MatchSet
{
    public Guid Id { get; set; }
    public Guid MatchId { get; set; }
    public short SetNo { get; set; }
    public short ScoreA { get; set; }
    public short ScoreB { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class Match
{
    public Guid Id { get; set; }
    public Guid TournamentId { get; set; }
    public Guid CategoryId { get; set; }
    public Guid ScoringRuleId { get; set; }
    public int RoundNo { get; set; }
    public int MatchNo { get; set; }
    public Guid? ParticipantARegistrationId { get; set; }
    public Guid? ParticipantBRegistrationId { get; set; }
    public Guid? WinnerRegistrationId { get; set; }
    public Guid? CourtId { get; set; }
    public Guid? RefereeId { get; set; }
    public DateTime? ScheduledStartAt { get; set; }
    public DateTime? ScheduledEndAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid? SubmittedByUserId { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public Guid? ConfirmedByUserId { get; set; }
    public DateTime? ConfirmedAt { get; set; }
    public Guid? PublishedByUserId { get; set; }
    public DateTime? PublishedAt { get; set; }
    public Guid? NextMatchId { get; set; }
    public short? WinnerSlot { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public int RowVersion { get; set; }
}

public sealed class Notification
{
    public Guid Id { get; set; }
    public Guid RecipientUserId { get; set; }
    public string NotificationType { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public Guid? CourseId { get; set; }
    public Guid? CourseEnrollmentId { get; set; }
    public Guid? TournamentId { get; set; }
    public Guid? TournamentRegistrationId { get; set; }
    public Guid? MatchId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ReadAt { get; set; }
}

public sealed class OrganizerProfile
{
    public Guid UserId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string? ContactEmail { get; set; }
    public string? ContactPhone { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public int RowVersion { get; set; }
}

public sealed class OutboxMessage
{
    public Guid Id { get; set; }
    public string EventName { get; set; } = string.Empty;
    public int EventVersion { get; set; }
    public string AggregateType { get; set; } = string.Empty;
    public Guid AggregateId { get; set; }
    public string Payload { get; set; } = string.Empty;
    public DateTime OccurredAt { get; set; }
    public DateTime AvailableAt { get; set; }
    public DateTime? PublishedAt { get; set; }
    public int AttemptCount { get; set; }
    public string? LastErrorCode { get; set; }
}

public sealed class PaymentTransaction
{
    public Guid Id { get; set; }
    public Guid PayerUserId { get; set; }
    public Guid? CourseEnrollmentId { get; set; }
    public Guid? TournamentRegistrationId { get; set; }
    public Guid? CoachProSubscriptionId { get; set; }
    public string Purpose { get; set; } = string.Empty;
    public long AmountVnd { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public string Provider { get; set; } = string.Empty;
    public string? PaymentMethod { get; set; }
    public string? ProviderReference { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? SettledAt { get; set; }
    public int RowVersion { get; set; }
}

public sealed class PaymentWebhookEvent
{
    public Guid Id { get; set; }
    public Guid PaymentTransactionId { get; set; }
    public string Provider { get; set; } = string.Empty;
    public string ProviderEventId { get; set; } = string.Empty;
    public DateTime SignatureVerifiedAt { get; set; }
    public string PayloadEvidence { get; set; } = string.Empty;
    public string ProcessingStatus { get; set; } = string.Empty;
    public DateTime ReceivedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
}

public sealed class Payout
{
    public Guid Id { get; set; }
    public Guid PayeeUserId { get; set; }
    public string PayeeRoleSnapshot { get; set; } = string.Empty;
    public DateOnly PeriodStart { get; set; }
    public DateOnly PeriodEnd { get; set; }
    public long GrossVnd { get; set; }
    public long CommissionVnd { get; set; }
    public long NetVnd { get; set; }
    public string Status { get; set; } = string.Empty;
    public string IdempotencyKey { get; set; } = string.Empty;
    public Guid? ApprovedByUserId { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public DateTime? SentAt { get; set; }
    public string? ProviderReference { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public int RowVersion { get; set; }
}

public sealed class Referee
{
    public Guid Id { get; set; }
    public Guid TournamentId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class RefreshSession
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid FamilyId { get; set; }
    public byte[] TokenHash { get; set; } = Array.Empty<byte>();
    public Guid? ReplacedBySessionId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? ConsumedAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public string? RevokeReason { get; set; }
    public string? CreatedByIp { get; set; }
    public string? UserAgent { get; set; }
    public string? DeviceLabel { get; set; }
    public Guid? CurrentFamilyId { get; set; }
}

public sealed class Refund
{
    public Guid Id { get; set; }
    public Guid PaymentTransactionId { get; set; }
    public long AmountVnd { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public Guid? CancellationPolicyId { get; set; }
    public string? CancellationPolicySnapshot { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
    public string? ProviderReference { get; set; }
    public Guid RequestedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}

public sealed class ScoringRule
{
    public Guid Id { get; set; }
    public Guid TournamentId { get; set; }
    public Guid CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int VersionNo { get; set; }
    public short BestOfSets { get; set; }
    public short PointsToWin { get; set; }
    public short WinByPoints { get; set; }
    public short? HardCapPoints { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class StudentProfile
{
    public Guid UserId { get; set; }
    public string? Area { get; set; }
    public string SkillLevel { get; set; } = string.Empty;
    public string? AvatarObjectKey { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public int RowVersion { get; set; }
}

public sealed class SystemSetting
{
    public string SettingKey { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public int VersionNo { get; set; }
    public Guid UpdatedByUserId { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class TournamentCategory
{
    public Guid Id { get; set; }
    public Guid TournamentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Format { get; set; } = string.Empty;
    public string? SkillLevel { get; set; }
    public long EntryFeeVnd { get; set; }
    public int MinimumEntries { get; set; }
    public int MaximumEntries { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class TournamentRegistrationMember
{
    public Guid RegistrationId { get; set; }
    public Guid CategoryId { get; set; }
    public Guid UserId { get; set; }
    public short MemberOrdinal { get; set; }
    public bool ActiveReservation { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid? ActiveCategoryId { get; set; }
    public Guid? ActiveUserId { get; set; }
}

public sealed class TournamentRegistration
{
    public Guid Id { get; set; }
    public Guid CategoryId { get; set; }
    public Guid ApplicantUserId { get; set; }
    public string Status { get; set; } = string.Empty;
    public long EntryFeeVndSnapshot { get; set; }
    public Guid CommissionRuleId { get; set; }
    public int CommissionRateBpsSnapshot { get; set; }
    public long CommissionVndSnapshot { get; set; }
    public long PaymentFeeVndSnapshot { get; set; }
    public Guid CancellationPolicyId { get; set; }
    public string CancellationPolicySnapshot { get; set; } = string.Empty;
    public string? RejectionReason { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public int RowVersion { get; set; }
}

public sealed class Tournament
{
    public Guid Id { get; set; }
    public Guid OrganizerUserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string VenueName { get; set; } = string.Empty;
    public string Area { get; set; } = string.Empty;
    public string TimeZoneId { get; set; } = string.Empty;
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public DateTime RegistrationDeadline { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Rules { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public int RowVersion { get; set; }
}

public sealed class User
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string NormalizedEmail { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string Role { get; set; } = string.Empty;
    public string AccountStatus { get; set; } = string.Empty;
    public DateTime? EmailVerifiedAt { get; set; }
    public int SecurityVersion { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public int RowVersion { get; set; }
}


