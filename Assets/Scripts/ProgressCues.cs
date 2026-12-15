using UnityEngine;

// Phase X milestone 32 (spec 165): progression moments get their own sound (Art/PhaseX/Refine/progress_audio.py).
// Listens to the systems' own events, so their code stays as it is:
//   guild rank raised -> Promotion, contract paid at the board -> ContractSealed, ability mastery rises -> Mastery.
// "Fitting" (camp and caravan fittings) is played by those systems when a fitting is installed.
public static class ProgressCues
{
    public static int Heard {get;private set;}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Listen()
    {
        GuildStanding.Promoted-=Promoted;GuildStanding.Promoted+=Promoted;
        GuildContracts.Paid-=Paid;GuildContracts.Paid+=Paid;
        AbilityMastery.LevelRaised-=Raised;AbilityMastery.LevelRaised+=Raised;
    }
    static void Promoted(GuildStanding.Rank r){Heard++;AudioCuePlayer.UI("Promotion",.42f);}
    static void Paid(Contract c){Heard++;AudioCuePlayer.UI("ContractSealed",.36f);}
    static void Raised(string ability,int level){Heard++;AudioCuePlayer.UI("Mastery",.34f);}
}
