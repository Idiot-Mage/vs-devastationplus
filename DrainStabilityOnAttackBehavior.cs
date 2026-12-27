using Vintagestory.API.Client;
using Vintagestory.API.Server;
using Vintagestory.API.Config;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.GameContent;
using Vintagestory.API.MathTools;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;
using Vintagestory.API;

namespace DevastationPlus;

public class DrainStabilityOnAttackBehavior : EntityBehavior{
    public override string PropertyName() => "drainStabilityOnAttack";
    
    JsonObject attributes;
    
    [DocumentAsJson("Optional","1")]
    public float amount {get; set;}
    
    public DrainStabilityOnAttackBehavior(Entity entity) : base(entity){
        
    }
    
    public override void Initialize(EntityProperties prop, JsonObject attributes){
        base.Initialize(prop,attributes);
        
        this.attributes = attributes;
        amount = attributes["amount"].AsFloat(1);
    }
    
    public override void DidAttack(DamageSource source, EntityAgent targetEntity,ref EnumHandling handled){
        base.DidAttack(source,targetEntity,ref handled);
        var ts = targetEntity.GetBehavior<EntityBehaviorTemporalStabilityAffected>();
        if(ts!=null){
            double am = targetEntity.WatchedAttributes.GetDouble("temporalStability")-amount/100f;
            targetEntity.WatchedAttributes.SetDouble("temporalStability",am);
            
            SimpleParticleProperties dustParticles = new SimpleParticleProperties(0,0,ColorUtil.ToRgba(255, 140, 210, 170),new Vec3d(),new Vec3d(),new Vec3f(),new Vec3f(),3f,0,1f,1f);
            dustParticles.MinVelocity = new Vec3f(-2f,-2f,-2f);
            dustParticles.AddVelocity = new Vec3f(4f,4f,4f);
            dustParticles.MinPos = new Vec3d(targetEntity.Pos.X,targetEntity.Pos.Y+1.2,targetEntity.Pos.Z);
            dustParticles.MinQuantity = amount*20;
            dustParticles.AddQuantity = amount*10;
            dustParticles.MinSize = 0.1f;
            dustParticles.MaxSize = 0.2f;
            dustParticles.LifeLength = 5f;
            dustParticles.ParticleModel = EnumParticleModel.Quad;
            dustParticles.GravityEffect = 0;
            
            //i dont know why i did it like this tbh
            if(source!=null && source.SourceEntity!=null){
                source.SourceEntity.World.SpawnParticles(dustParticles);
            }
        }
    }
}
