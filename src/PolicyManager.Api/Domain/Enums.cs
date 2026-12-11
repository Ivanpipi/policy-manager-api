namespace PolicyManager.Api.Domain;

public enum ProductType
{
    Auto,
    Home,
    Life
}

public enum PolicyStatus
{
    Draft,
    Active,
    Cancelled
}

public enum ClaimStatus
{
    Open,
    Approved,
    Rejected
}
