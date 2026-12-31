using Meitou.Modding;
using Meitou.Data.Ui;
using Meitou.Simulation;
using Meitou.Localisation;
using HarmonyLib;
namespace Lolu.AnimalArmour;
public sealed class Plugin:IMod {
 public void Initialize(ModContext context){
    AnimalVisual.Install(context.Harmony,context.Data,context.Log);
    AnimalCombat.Install(context.Harmony);
    AnimalSpawn.Install(context.Harmony);
    Install();
    context.Log("[Lolu_AnimalArmour] v0.0.4 animal body slot, mesh, combat and NPC gear installed");
 }
 public static void Install(){
    var type=typeof(IMod).Assembly.GetType("Meitou.Game.Ui.InventoryLayout",true)!;
    new Harmony("Lolu.AnimalArmour").Patch(AccessTools.Method(type,"CloseSlots"),prefix:new HarmonyMethod(typeof(Plugin),nameof(Add)));
 }
 static void Add(List<UiControl> __0,CharacterSnapshot __1){
    if(!__1.Animal)return;
    var list=__0;
    if(list.Any(c=>c.Name=="armour"))return;
    var bag=list.Find(c=>c.Name=="backpack_attach");
    var title=list.Find(c=>c.Name=="MainSectionName");
    if(bag==null||title==null||bag.Bounds.Height<=0)return;
    float y=title.Bounds.Y,h=bag.Bounds.Height, pad=h/16, line=Math.Max(title.Bounds.Height,h/5);
    float extra=h+line+2*pad;
    for(int i=0;i<list.Count;i++){
        var c=list[i];
        UiRect Move(UiRect r)=>r.Y>=y?r with{Y=r.Y+extra}:r.Y+r.Height>y?r with{Height=r.Height+extra}:r;
        list[i]=c with{Bounds=Move(c.Bounds),Clip=c.Clip is {} clip?Move(clip):null};
    }
    var b=bag.Bounds with{Y=y+pad+line};
    list.Add(title with{Name="LoluAnimalArmourTitle",Caption=Loc.Tr("Armor"),Bounds=b with{Y=y+pad,Height=line},Clip=null,Action="",Pickable=false});
    list.Add(bag with{Name="armour",Bounds=b,Clip=null,Action=bag.Action.Replace("backpack_attach","armour"),Argument=bag.Argument.Replace("backpack_attach","armour"),Properties=new Dictionary<string,string>(bag.Properties)});
 }
}
