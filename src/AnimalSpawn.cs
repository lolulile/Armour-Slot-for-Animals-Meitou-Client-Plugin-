using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Meitou.Data;
using Meitou.Data.Characters;
using Meitou.Data.Fcs;
using Meitou.Data.Gameplay;
using Meitou.Simulation;
using Meitou.Simulation.Items;
using Meitou.Simulation.Population;

namespace Lolu.AnimalArmour;
internal static class AnimalSpawn
{
    internal static void Install(Harmony harmony)
    {
        var type=typeof(World).Assembly.GetType("Meitou.Simulation.Bodies.CharacterAssembly",true)!;
        var method=AccessTools.Method(type,"Attach",[typeof(CharacterId),typeof(CharacterCold),typeof(CharacterHot).MakeByRefType(),
            typeof(GameRecord),typeof(GameRecord),typeof(ulong),typeof(float)]);
        harmony.Patch(method,transpiler:new HarmonyMethod(typeof(AnimalSpawn),nameof(Inject)));
    }

    // Only fresh Attach. AttachSaved never enters here. Insert before visuals, fighter, speed and spawn observers.
    static IEnumerable<CodeInstruction> Inject(IEnumerable<CodeInstruction> instructions,MethodBase original)
    {
        var code=instructions.ToList();
        var data=AccessTools.GetDeclaredFields(original.DeclaringType!).Single(f=>!f.IsStatic && f.FieldType==typeof(PopulationData));
        var setter=AccessTools.PropertySetter(typeof(CharacterCold),nameof(CharacterCold.Inventory));
        int at=Enumerable.Range(0,code.Count).Single(i=>code[i].Calls(setter));
        code.InsertRange(at+1,new CodeInstruction[]{
            new(OpCodes.Ldarg_0),new(OpCodes.Ldfld,data),new(OpCodes.Ldarg_1),new(OpCodes.Ldarg_2),
            new(OpCodes.Ldarg_S,(byte)4),new(OpCodes.Ldarg_S,(byte)6),new(OpCodes.Call,AccessTools.Method(typeof(AnimalSpawn),nameof(Dress)))});
        return code;
    }

    static void Dress(PopulationData data,CharacterId id,CharacterCold cold,GameRecord? record,ulong seed)
    {
        if(record?.Type!=FcsRecordType.AnimalCharacter || cold.IsPlayer ||
           (data.PlayerFaction>=0 && cold.Faction==data.PlayerFaction) ||
           cold.Race is not {} race || string.IsNullOrEmpty(race.StringId) || cold.Inventory is not {} inv)return;
        var refs=record.GetReferences("clothing");
        if(refs.Count==0 || inv.Items.Exists(x=>x.Section=="armour"))return;
        // Independent, deterministic draws; the index zero is a real candidate.
        ulong key=Rng.Key(id);
        const ulong salt=0x4C6F6C7541524D00UL;
        long total=0;
        string? chosen=null;
        for(int i=0;i<refs.Count;i++){
            var r=refs[i];
            int weight=r.Values.Value1;
            if(weight<=0 || data.Db.Find(r.TargetStringId) is not {Type:FcsRecordType.Armour} item ||
               item.GetInt("slot")!=(int)AttachSlot.Body)continue;
            var (only,never)=RaceLimiter.Of(item);
            var ask=WearAsks.Of(cold,item.StringId,"armour") with {Animal=true};
            if(!RaceLimiter.Allows(only,never,ask))continue;
            total+=weight;
            // Weighted reservoir: quantity <= 0 contributes a chance of no armour.
            if(total==weight || (double)Rng.Float(Rng.Hash(seed,key,RngPurpose.Spawn,salt+(uint)i))*total<weight)
                chosen=r.Values.Value0>0?item.StringId:null;
        }
        if(chosen==null)return;
        int grade=Math.Clamp(record.GetInt("armour grade"),0,5);
        if(grade<5 && Rng.Int(Rng.Hash(seed,key,RngPurpose.Spawn,salt-1),100)<record.GetInt("armour upgrade chance"))grade++;
        if(data.Items.Create(chosen,1,CharacterGenerator.QualityOfGrade(grade)) is {} gear)
            InventoryCommands.TryEquip(inv,gear,cold);
    }
}
