using HarmonyLib;
using Meitou.Data;
using Meitou.Data.Characters;
using Meitou.Data.Fcs;
using Meitou.Data.Gameplay;
using Meitou.Simulation;
using Meitou.Simulation.Items;
using System.Runtime.CompilerServices;
namespace Lolu.AnimalArmour;

internal static class AnimalVisual
{
    // Only derived looks are keys. Never write to a shared GeneratedAppearances entry.
    sealed record Source(CharacterAppearance Original, Gear Id);
    readonly record struct Gear(string Record,string Material,string Colour,bool? Dye);
    static readonly ConditionalWeakTable<CharacterAppearance,Source> variants=new();
    static readonly System.Reflection.MethodInfo copy=AccessTools.Method(typeof(CharacterAppearance),"CopyFull");
    static readonly System.Reflection.MethodInfo bag=AccessTools.PropertySetter(typeof(CharacterAppearance),"AnimalBackpack");
    static readonly System.Reflection.MethodInfo wear=AccessTools.Method(typeof(CharacterAppearance),"AddWorn");
    static GameDatabase db=null!;
    static Action<string> log=null!;
    static int messages;
    internal static void Install(Harmony harmony,GameDatabase data,Action<string> logger)
    {
        db=data;log=logger;
        var type=typeof(World).Assembly.GetType("Meitou.Simulation.Bodies.CharacterAssembly",true)!;
        if(copy==null || bag==null || wear?.GetParameters().Length!=6)throw new MissingMethodException("Expected Meitou 0.57.0 appearance methods");
        harmony.Patch(AccessTools.Method(type,"MatchAnimalBag"),postfix:new HarmonyMethod(typeof(AnimalVisual),nameof(AfterBag)));
    }
    static CharacterAppearance Original(CharacterAppearance look)=>variants.TryGetValue(look,out var s)?s.Original:look;
    static CharacterAppearance Dress(CharacterAppearance look,GameRecord record,Gear gear)
    {
        if(variants.TryGetValue(look,out var source)){
            if(source.Id==gear)return look;
            look=source.Original;
        }
        var result=(CharacterAppearance)copy.Invoke(look,null)!;
        if(ReferenceEquals(result.Parts,look.Parts))throw new InvalidOperationException("Shared part list");
        bag.Invoke(result,[look.AnimalBackpack]);
        var mat=gear.Material.Length>0?db.Find(gear.Material):null;
        var colour=gear.Colour.Length>0?db.Find(gear.Colour):null;
        var standard=ItemColours.Of(db,record);
        colour=gear.Dye==false?(ItemColours.HasDontColorise(record)?null:standard):colour??standard;
        wear.Invoke(result,[record,false,new List<GameRecord>{record},mat,colour,gear.Dye]);
        var part=result.Parts.Skip(look.Parts.Count).FirstOrDefault(p=>p.Record==record);
        if(Interlocked.Increment(ref messages)<=20)log($"[AnimalArmour] {record.StringId} mesh={part?.Mesh??"(missing)"} bag={look.AnimalBackpack?.StringId}");
        if(part==null)return look;
        variants.Add(result,new Source(look,gear));
        return result;
    }
    static void AfterBag(CharacterCold __0)
    {
        var c=__0;
        if(c.Appearance is not {Animal:not null} look || c.Inventory is not {} inventory)return;
        var baseLook=Original(look);
        bool hideBag=inventory.Backpack!=null && c.HiddenSlots?.Contains("backpack_attach")==true;
        var bare=hideBag?c.OwnAppearance:null;
        var item=inventory.Items.Find(i=>i.Section=="armour" && i.Type==FcsRecordType.Armour);
        try{
            if(item!=null && db.Find(item.Record) is {Type:FcsRecordType.Armour} record){
                var key=new Gear(item.Record,item.MaterialId,item.ColourId,item.DyeEnabled);
                var full=Dress(look,record,key);
                var own=c.HiddenSlots?.Contains("armour")==true ? Original(bare??look)
                    : bare!=null?Dress(bare,record,key):null;
                c.Appearance=full;
                c.OwnAppearance=own;
                return;
            }
        }catch(Exception ex){log("[AnimalArmour] visual skipped: "+ex.GetBaseException().Message);}
        c.Appearance=baseLook;
        c.OwnAppearance=bare==null?null:Original(bare);
    }
}
