using Verse;
using Verse.Sound;

namespace Chickenmancy;
internal static class Voice {
    internal static void Cue(string name,Map map,IntVec3 cell,bool magic=false) {
        if(map!=Find.CurrentMap||!cell.InBounds(map)||cell.Fogged(map)||magic&&!Trial.Effects)return;
        var sound=DefDatabase<SoundDef>.GetNamedSilentFail(name);
        if(sound==null)return;
        // A different audio setting must not advance the game's decision stream.
        Rand.PushState(Gen.HashCombineInt(Find.TickManager.TicksGame,cell.GetHashCode()));
        try {sound.PlayOneShot(SoundInfo.InMap(new TargetInfo(cell,map)));}
        finally {Rand.PopState();}
    }
}
