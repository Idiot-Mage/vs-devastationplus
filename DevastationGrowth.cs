using Vintagestory.API.Client;
using Vintagestory.API.Server;
using Vintagestory.API.Config;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;
using System;
using TemporalityPlus;

namespace DevastationPlus;

public class DevastationGrowth : Block{
    private TemporalityDevastationSystem tds;
    private DevastationManager dm;
    private void GetSystems(IWorldAccessor world){
        tds = world.Api.ModLoader.GetModSystem<TemporalityDevastationSystem>();
        dm = world.Api.ModLoader.GetModSystem<DevastationManager>();
    }
    
    public override void OnBlockPlaced(IWorldAccessor world, BlockPos pos, ItemStack stack){
        base.OnBlockPlaced(world,pos,stack);
        if(dm==null || tds==null){GetSystems(world);}
        
        if(world.Api.Side == EnumAppSide.Client || stack==null){return;}
        tds.AddDevastationToChunk(0,pos,0,0,0);
        dm.blockQueue.Add(new Vec3d(pos.X,pos.Y,pos.Z));
    }
    
    public override void OnBlockRemoved(IWorldAccessor world, BlockPos pos){
        base.OnBlockRemoved(world,pos);
        if(world.Api.Side == EnumAppSide.Client){return;}
        if(dm==null || tds==null){GetSystems(world);}

        if(dm.blockQueue.Count>0 && dm.blockQueue.Contains(new Vec3d(pos.X,pos.Y,pos.Z))){
            dm.blockQueue.Remove(new Vec3d(pos.X,pos.Y,pos.Z));
        }
        
        tds.RemoveDevastationFromChunk(pos);
    }
    
    public override void OnNeighbourBlockChange(IWorldAccessor world, BlockPos pos, BlockPos neiPos){
        if(pos==null || neiPos==null){return;}
        base.OnNeighbourBlockChange(world,pos,neiPos);
        if(dm==null || tds==null){GetSystems(world);}
        
        
        ICoreServerAPI sapi = world.Api as ICoreServerAPI;
        if(sapi!=null){            
            if(!dm.blockQueue.Contains(new Vec3d(neiPos.X,neiPos.Y,neiPos.Z))){
                dm.blockQueue.Add(new Vec3d(pos.X,pos.Y,pos.Z));
                
                IServerChunk cc = sapi.WorldManager.GetChunk(pos);
                if(cc==null){return;}
                if(tds.chunkCache.TryGetValue(cc,out DevastationChunkData data)){
                    if(data.devDict.TryGetValue(pos,out DevastationData dd)){
                        dd.edge=true;
                        cc.MarkModified();
                    }
                }
            }
        }
    }
}
