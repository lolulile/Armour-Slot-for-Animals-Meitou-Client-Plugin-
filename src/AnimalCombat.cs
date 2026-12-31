using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Meitou.Data.Fcs;
using Meitou.Simulation;
using Meitou.Simulation.Combat;
using Meitou.Simulation.Items;
using Meitou.Simulation.Population;

namespace Lolu.AnimalArmour;

internal static class AnimalCombat
{
    internal static void Install(Harmony harmony)
    {
        var type=typeof(World).Assembly.GetType("Meitou.Simulation.Bodies.CharacterAssembly",true)!;
        var method=AccessTools.Method(type,"MakeAnimalFighter");
        if(method.IsStatic || method.GetParameters() is not [_,{ParameterType:var inventory}] || inventory!=typeof(Inventory))
            throw new MissingMethodException("Expected Meitou 0.57.0 MakeAnimalFighter");
        harmony.Patch(method,transpiler:new HarmonyMethod(typeof(AnimalCombat),nameof(Inject)));
    }

    // Keep PackOf, the natural weapon roll, IsAnimal and WeaponDrawn exactly as the game sets them.
    static IEnumerable<CodeInstruction> Inject(IEnumerable<CodeInstruction> instructions,MethodBase original)
    {
        var code=instructions.ToList();
        var data=AccessTools.GetDeclaredFields(original.DeclaringType!).Single(f=>!f.IsStatic && f.FieldType==typeof(PopulationData));
        var ctor=AccessTools.Constructor(typeof(Fighter),[typeof(WeaponInstance),typeof(IEnumerable<ArmourPiece>),typeof(float?),typeof(float),typeof(int),typeof(float)]);
        int index=Enumerable.Range(0,code.Count).Single(i=>code[i].opcode==OpCodes.Newobj && Equals(code[i].operand,ctor));
        var load=new CodeInstruction(OpCodes.Ldarg_2);
        load.labels.AddRange(code[index].labels);
        load.blocks.AddRange(code[index].blocks);
        code.RemoveAt(index);
        code.InsertRange(index,new CodeInstruction[]{load,new(OpCodes.Ldarg_0),new(OpCodes.Ldfld,data),
            new(OpCodes.Call,AccessTools.Method(typeof(AnimalCombat),nameof(Create)))});
        return code;
    }

    static Fighter Create(WeaponInstance? weapon,IEnumerable<ArmourPiece>? existing,float? stealth,float athletics,
        int skill,float speed,Inventory inventory,PopulationData data)
    {
        // One KEP-style body slot. Ignore loose, spare and carried items.
        var item=inventory.Items.Find(i=>i.Section=="armour" && i.Type==FcsRecordType.Armour);
        if(existing!=null || item==null || data.Combat.Armour(item.Record) is not {} armour)
            return new Fighter(weapon,existing,stealth,athletics,skill,speed);
        var piece=ArmourPiece.Create(armour,ArmourPiece.QualityOf(armour,item.Level),ArmourPiece.Graded(armour,item.Level));
        return new Fighter(weapon,[piece],stealth,athletics,skill,speed){ArmourItems=[item]};
    }
}
