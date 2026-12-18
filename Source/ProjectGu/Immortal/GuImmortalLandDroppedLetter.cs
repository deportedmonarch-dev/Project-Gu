using System.Collections.Generic;
using Verse;

namespace ProjectGu.Immortal
{
    public sealed class GuImmortalLandDroppedLetter : ChoiceLetter
    {
        private string environmentId;
        internal GuImmortalEnvironmentId EnvironmentId => new(environmentId);

        internal static void Notify(GuImmortalEnvironmentRecord land, Pawn formerOwner)
        {
            var def = DefDatabase<LetterDef>.GetNamed("GU_ImmortalLandDropped");
            string location = land.Placement.Site.HasValue ? "The land remains in the world."
                : "The land's location could not be resolved.";
            var letter = (GuImmortalLandDroppedLetter)LetterMaker.MakeLetter("Blessed land sealed",
                $"{formerOwner.LabelShort} died. Their blessed land is now ownerless. Occupants can leave through an existing exit. New entry is sealed. {location}", def);
            letter.environmentId = land.Id.Value;
            Find.LetterStack.ReceiveLetter(letter);
        }

        public override IEnumerable<DiaOption> Choices
        {
            get
            {
                if (GuImmortalEnvironments.Instance?.Record(EnvironmentId) is { } land)
                {
                    yield return new DiaOption("Inspect blessed land")
                    {
                        action = () => GuImmortalRemoteView.Inspect(land),
                        resolveTree = true
                    };
                    if (land.LiveMap is { } map)
                        yield return new DiaOption("View blessed land")
                        {
                            action = () => GuImmortalRemoteView.Open(land, map),
                            resolveTree = true
                        };
                }
                yield return Option_Postpone;
                yield return Option_Close;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref environmentId, "guImmortalNoticeEnvironment");
        }
    }
}
