using Verse;

namespace ProjectGu.Contracts
{
    public enum GuAccessOperation { Pickup, Feed, Provision, Collect, ApertureStore, Capture }

    /// <summary>Social permission for an otherwise physically possible Gu operation.</summary>
    public interface IGuAccessPolicy
    {
        bool Allows(GuAccessOperation operation, Pawn actor, string guId);
    }

    internal sealed class GuAllowAllAccess : IGuAccessPolicy
    {
        public bool Allows(GuAccessOperation operation, Pawn actor, string guId) => true;
    }
}
