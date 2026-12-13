
namespace ProofReadyAI.API.Models;

public static class CaseStatuses
{
    public const string Created = "Created";
    public const string UnderReview = "UnderReview";
    public const string ReadyForReview = "ReadyForReview";

    public static readonly string[] All =
    {
        Created,
        UnderReview,
        ReadyForReview
    };
}
