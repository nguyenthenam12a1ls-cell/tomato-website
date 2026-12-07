namespace Tomato.Domain.Enums;

public enum UserRole
{
    User,
    Admin,
    Merchant
}

public enum UserStatus
{
    Active,
    Blocked
}

public enum ApprovalStatus
{
    Pending,
    Approved,
    Rejected,
    Suspended
}
