using Vintagestory.API.Client;
using Vintagestory.API.Server;
using Vintagestory.API.Config;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;
using System;
using System.Text;

namespace DevastationPlus;

public class ItemCleaner : Item{
    public override int GetMergableQuantity(ItemStack sinkStack, ItemStack sourceStack, EnumMergePriority priority){
		if(priority == EnumMergePriority.DirectMerge && sourceStack.ItemAttributes?["nightVisionFuelHours"].AsFloat(0) > 0){
			return 1;
		}

		return base.GetMergableQuantity(sinkStack, sourceStack, priority);
	}
	
	public override void TryMergeStacks(ItemStackMergeOperation op){
		if(op.CurrentPriority == EnumMergePriority.DirectMerge){
			int old = op.SinkSlot.Itemstack.Attributes.GetInt("fuel",0);
            if(old>5400){return;}
			op.SinkSlot.Itemstack.Attributes.SetInt("fuel",old+1000);
			
			op.MovedQuantity=1;
			op.SourceSlot.TakeOut(1);
			op.SinkSlot.MarkDirty();
		}
	}
	
	public override void OnHeldInteractStart(ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, bool firstEvent, ref EnumHandHandling handHandling){
    handHandling = EnumHandHandling.Handled;  
        ItemStack stack = slot.Itemstack;
        int fuel = stack.Attributes.GetInt("fuel",0);
        
        if(fuel<=0){
            return;
        }
        
        if(byEntity.World.Side == EnumAppSide.Server && blockSel!=null){
            var dm = byEntity.World.Api.ModLoader.GetModSystem<DevastationManager>();
            int size = 5;
            for(int x=-size; x<size; x++){
                for(int y=-size*5; y<size*5; y++){
                    for(int z=-size; z<size; z++){
                        BlockPos p = new BlockPos((int)(x/2),y,(int)(z/2));
                        
                        if(dm.UncorruptBlock(blockSel.Position+p)){
                            fuel = stack.Attributes.GetInt("fuel",0);
                            if(byEntity.World.Rand.Next(0,4)==1){
                                stack.Attributes.SetInt("fuel",fuel-1);
                            }
                            SpawnPart(new Vec3d(blockSel.Position.X+p.X,blockSel.Position.Y+p.Y,blockSel.Position.Z+p.Z),byEntity.World);
                        }
                    }
                }
            }
            
            slot.MarkDirty();
        }
    }
    
    private void SpawnPart(Vec3d pos,IWorldAccessor world){
        SimpleParticleProperties dustParticles = new SimpleParticleProperties(500,500,ColorUtil.ToRgba(255, 140, 210, 255),new Vec3d(),new Vec3d(),new Vec3f(),new Vec3f(),3f,0.05f,0.5f,4f);
        dustParticles.SelfPropelled = true;
        dustParticles.WithTerrainCollision = false;
        dustParticles.addLifeLength = 5;
        dustParticles.MinPos = pos;
        dustParticles.MinQuantity = 1;
        dustParticles.AddVelocity = new Vec3f(0f,0f,0f);
        dustParticles.MinVelocity = new Vec3f(0f,3f,0f);
        dustParticles.MinSize = 4f;
        dustParticles.MaxSize = 6f;
        dustParticles.LifeLength = 2f;
        dustParticles.GravityEffect = 0;
        dustParticles.OpacityEvolve = new EvolvingNatFloat(EnumTransformFunction.LINEAR, -255);
        world.SpawnParticles(dustParticles);
    }
    
	public override void GetHeldItemInfo(ItemSlot inSlot, StringBuilder dsc, IWorldAccessor world, bool withDebugInfo){
		base.GetHeldItemInfo(inSlot, dsc, world, withDebugInfo);
        int fuel = inSlot.Itemstack.Attributes.GetInt("fuel",0);
        if(fuel>0){
            float num = fuel/1000f;
            string s = $"Charge: {num:F2}";
            dsc.AppendLine(s);
        }else{
            dsc.AppendLine("No charge remaining, temporal gears required.\n\n\nnote: please pretend this item has a cool animation, for some reason making item animations work is really annoying and i couldnt figure it out");
        }
    }
}
