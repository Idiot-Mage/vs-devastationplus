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

public class StabilityDrainAuraBehavior : EntityBehavior{
    public override string PropertyName() => "stabilityDrainAura";
    
    JsonObject attributes;
    
    [DocumentAsJson("Optional","1")]
    public float amount {get; set;}
    
    [DocumentAsJson("Optional","5")]
    public float range {get; set;}
    
    public StabilityDrainAuraBehavior(Entity entity) : base(entity){
        
    }
    
    public override void Initialize(EntityProperties prop, JsonObject attributes){
        base.Initialize(prop,attributes);
        
        this.attributes = attributes;
        amount = attributes["amount"].AsFloat(1)/100f;
        range = attributes["range"].AsFloat(5);
    }
    
    private void SpawnParticles(Vec3f vel,Vec3d pos){
        SimpleParticleProperties dustParticles = new SimpleParticleProperties(0,0,ColorUtil.ToRgba(255, 140, 210, 170),new Vec3d(),new Vec3d(),new Vec3f(),new Vec3f(),3f,0,1f,1f);
        dustParticles.MinVelocity = vel*(amount*50);
        dustParticles.AddVelocity = (vel*0.5f);
        dustParticles.MinPos = pos;
        dustParticles.MinQuantity = 2;
        dustParticles.AddQuantity = entity.World.Rand.Next(-1,1);
        dustParticles.MinSize = 0.1f;
        dustParticles.MaxSize = 0.2f;
        dustParticles.LifeLength = 0.2f;
        dustParticles.ParticleModel = EnumParticleModel.Quad;
        dustParticles.GravityEffect = 0;
        dustParticles.WithTerrainCollision = false;
        
        entity.World.SpawnParticles(dustParticles);
    }
    
    public override void OnGameTick(float dt){
        if(entity.GetBehavior<EntityBehaviorHealth>()?.Health<=0){return;}
        
        Vec3d pos = new Vec3d(entity.Pos.X,entity.Pos.Y,entity.Pos.Z);
        Entity[] entities = entity.World.GetEntitiesAround(pos,range,range);
        
        foreach(Entity e in entities){
            var ts = e.GetBehavior<EntityBehaviorTemporalStabilityAffected>();
            if(ts!=null){
                double am = e.WatchedAttributes.GetDouble("temporalStability") - ((double)(amount*dt));
                e.WatchedAttributes.SetDouble("temporalStability",am);
                
                Vec3d epos = new Vec3d(e.Pos.X,e.Pos.Y,e.Pos.Z);
                Vec3f vel = (new Vec3f((float)pos.X,(float)pos.Y,(float)pos.Z) - new Vec3f((float)epos.X,(float)epos.Y,(float)epos.Z)).Normalize() * 3f;
                SpawnParticles(vel,new Vec3d(epos.X,epos.Y+1.2,epos.Z));
            }
        }
    }
}
