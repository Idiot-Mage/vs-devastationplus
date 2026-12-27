using System.Text;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.Server;
using Vintagestory.GameContent;
using Vintagestory.API.MathTools;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.Util;
using System;
using TemporalityPlus;

namespace DevastationPlus;

public class BERotward : BlockEntity{
    private ICoreServerAPI sapi;
    private DevastationManager dm;
    public double fuelDays = 0;
    private double lastCheckedDays;
    private int protectionDistance = 100;
    public bool active = false;
    BlockEntityAnimationUtil animUtil;
    private SimpleParticleProperties dustParticles;
    private Preventation myPrev;
    
    private ICoreClientAPI capi;
    private long sl;
    private long cl;
    public override void Initialize(ICoreAPI api){
        base.Initialize(api);
        sapi = api as ICoreServerAPI;
        capi = api as ICoreClientAPI;
        
        myPrev = new Preventation{
            pos = new Vec3d(Pos.X,Pos.Y,Pos.Z),
            size = protectionDistance
        };
        
        if(sapi!=null){
            dm = sapi.ModLoader.GetModSystem<DevastationManager>();
            sl = api.Event.RegisterGameTickListener(ServerTick,5000);
        }
        animUtil = GetBehavior<BEBehaviorAnimatable>().animUtil;
        
        if(sapi == null && active){
            Activate();
        }
        
        if(capi!=null){
            cl = capi.Event.RegisterGameTickListener(ClientTick,500);
            dustParticles = new SimpleParticleProperties(
                    500,                         // Min particles
                    500,                        // Max particles
                    ColorUtil.ToRgba(255, 140, 210, 255), // Color
                    new Vec3d(),    // Min position
                    new Vec3d(),    // Max position
                    new Vec3f(),    // Min velocity
                    new Vec3f(),    // Max velocity
                    3f,            // Life length
                    0.05f,          // Gravity effect
                    0.5f,           // Min size
                    4f              // Max size
            );
            dustParticles.SelfPropelled = true;
            dustParticles.WithTerrainCollision = false;
            dustParticles.addLifeLength = 5;
        }
        
        lastCheckedDays = Api.World.Calendar.TotalDays;
    }
    
    private void EnableGrowth(){
        var td = sapi.ModLoader.GetModSystem<TemporalityDevastationSystem>();
        
        for(int x=-protectionDistance+1; x<protectionDistance+1; x+=32){
            for(int y=-protectionDistance+1; y<protectionDistance+1; y+=32){
                for(int z=-protectionDistance+1; z<protectionDistance+1; z+=32){
                    IServerChunk chunk = sapi.WorldManager.GetChunk(new BlockPos(Pos.X+x,Pos.Y+y,Pos.Z+z));
                    if(chunk==null){continue;}
                    if(td.chunkCache.TryGetValue(chunk, out var d)){
                        foreach(BlockPos p in d.devDict.Keys){
                            Vec3d pp = new Vec3d(p.X,p.Y,p.Z);
                            if(pp.DistanceTo(new Vec3d(Pos.X,Pos.Y,Pos.Z))<protectionDistance+2){
                                dm.blockQueue.Add(pp);
                                d.devDict[p].edge = true;
                                chunk.MarkModified();
                            }
                        }
                    }
                }
            }
        }
    }
    
    public override void OnBlockBroken(IPlayer plyr = null){
        base.OnBlockBroken(plyr);
        if(capi==null && dm.preventList.Contains(myPrev)){
            dm.preventList.Remove(myPrev);
        }
        
        if(capi!=null){
            capi.Event.UnregisterGameTickListener(cl);
        }else{
            sapi.Event.UnregisterGameTickListener(sl);
            EnableGrowth();
        }
    }
    
    private void ClientTick(float dt){
        if(!active){return;}
        
        for(int i=0; i<360; i++){
            if(capi.World.Rand.Next(0,2)!=1){continue;}
            double x = protectionDistance * Math.Cos(i);
            double z = protectionDistance * Math.Sin(i);
            dustParticles.MinPos = new Vec3d(Pos.X+x,Pos.Y+capi.World.Rand.Next(-10,0),Pos.Z+z);
            dustParticles.AddPos = new Vec3d(capi.World.Rand.Next(-3,3),0,capi.World.Rand.Next(-3,3));
            dustParticles.MinQuantity = 1;
            dustParticles.AddVelocity = new Vec3f(0f,0f,0f);
            dustParticles.MinVelocity = new Vec3f(0f,0.5f,0f);
            dustParticles.MinSize = 4f;
            dustParticles.MaxSize = 6f;
            dustParticles.LifeLength = 2f;
            dustParticles.GravityEffect = -0.05f;
            dustParticles.OpacityEvolve = new EvolvingNatFloat(EnumTransformFunction.LINEAR, -255);
            dustParticles.WithTerrainCollision = false;
            
            capi.World.SpawnParticles(dustParticles);
        }
    }
    
    private void ServerTick(float dt){
        if(active && dm!=null && !dm.preventList.Contains(myPrev)){
            dm.preventList.Add(myPrev);
        }
        
        if(active){
            fuelDays -= Api.World.Calendar.TotalDays - lastCheckedDays;
            MarkDirty(false);
        }
        
        if(fuelDays<=0){
            Deactivate();
        }
        
        lastCheckedDays = Api.World.Calendar.TotalDays;
    }
    
    private void Activate(bool spawnPart = true){
        if(fuelDays<=0){
            active=false;
            return;
        }
        
        active = true;
        
        if(Api?.World?.Calendar!=null){
            lastCheckedDays = Api.World.Calendar.TotalDays;
        }
        
        animUtil?.StartAnimation(new AnimationMetaData() { Animation = "active", Code = "active", EaseInSpeed = 1, EaseOutSpeed = 2, AnimationSpeed = 1f });
        MarkDirty(true);
        
        /*if(capi!=null && spawnPart && Pos!=null && dustParticles!=null){
            dustParticles.MinPos = new Vec3d(Pos.X+0.5,Pos.Y+4.5,Pos.Z+0.5);
            dustParticles.MinQuantity = 500;
            dustParticles.MinVelocity = new Vec3f(-5f,-5f,-5f);
            dustParticles.AddVelocity = new Vec3f(10f,10f,10f);
            dustParticles.MinSize = 0.5f;
            dustParticles.MaxSize = 3.5f;
            dustParticles.GravityEffect = 0.05f;
            dustParticles.LifeLength = 10f;
            dustParticles.OpacityEvolve = new EvolvingNatFloat(EnumTransformFunction.LINEAR, 0);
            Api.World.SpawnParticles(dustParticles);
        }*/
    }
    
    private void Deactivate(){
        if(active && capi==null){
            dm.preventList.Remove(myPrev);
            EnableGrowth();
        }
        
        active = false;
        animUtil?.StopAnimation("active");
        MarkDirty(true);
    }
    
    public bool OnInteract(BlockSelection blockSel, IPlayer byPlayer){
        var slot = byPlayer.InventoryManager.ActiveHotbarSlot;
        if(slot.Empty){
            if(active){
                Deactivate();
            }else{
                Activate();
            }
            return true;
        }
        
        if(slot.Itemstack.ItemAttributes?.IsTrue("riftwardFuel") == true && fuelDays<=14){
            fuelDays += slot.Itemstack.ItemAttributes["rifwardfuelDays"].AsDouble(7);
            slot.TakeOut(1);
            Activate();
        }
        
        return true;
    }
    
    
    //copied from source
    public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor worldAccessForResolve)
    {
        base.FromTreeAttributes(tree, worldAccessForResolve);

        fuelDays = tree.GetDouble("fuelUntilTotalDays", 0);
        lastCheckedDays = tree.GetDouble("lastUpdateTotalDays");
        active = tree.GetBool("on");

        if (active) Activate(false);
        else Deactivate();
    }

    public override void ToTreeAttributes(ITreeAttribute tree)
    {
        base.ToTreeAttributes(tree);

        tree.SetDouble("lastUpdateTotalDays", lastCheckedDays);
        tree.SetDouble("fuelUntilTotalDays", fuelDays);
        tree.SetBool("on", active);
    }

    public override void GetBlockInfo(IPlayer forPlayer, StringBuilder dsc)
    {
        base.GetBlockInfo(forPlayer, dsc);

        if (fuelDays <= 0)
        {
            dsc.AppendLine(Lang.Get("Out of power. Recharge with temporal gears."));
        } else
        {
            dsc.AppendLine(Lang.Get("Charge for {0:0.#} days", fuelDays));
        }
    }
    
    public override bool OnTesselation(ITerrainMeshPool mesher, ITesselatorAPI tessThreadTesselator)
    {
        if (animUtil?.animator == null)
        {
            animUtil?.InitializeAnimator("rotward");
        }

        return base.OnTesselation(mesher, tessThreadTesselator);
    }
}
