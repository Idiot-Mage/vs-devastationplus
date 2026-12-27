using Vintagestory.API.Client;
using Vintagestory.API.Server;
using Vintagestory.API.Config;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;
using System;
using System.Collections.Generic;
using TemporalityPlus;
using System.Runtime.CompilerServices;
using System.Linq;
using HarmonyLib;
using ProtoBuf;
using Vintagestory.API.Util;

namespace DevastationPlus;

public class Preventation{
    public int size;
    public Vec3d pos;
}

public struct BlockDevastation{      
    public string setBlock;
    public string setBlockNamespace;
    public string reversionBlock;
    public string reversionBlockNamespace;
}

public class DevastationManager : ModSystem{    
    private static ICoreServerAPI api;
    private TemporalityDevastationSystem temporalityDev;
    public readonly HashSet<Vec3d> blockQueue = new();
    private TemporalityDevastationPlusSystem tds;
    private IServerNetworkChannel serverChannel;
    private static int maxGrowthHeight = 96;
    private static int minGrowthHeight = -5;
    private int minDevReq = 1500;
    public readonly HashSet<Preventation> preventList = new(); 
    private DevastationConfig dconf;
    public Dictionary<string,BlockDevastation> blockList;
    
    [ProtoContract]
    public class DevData{
        [ProtoMember(1)]
        public bool inDev;
    }
        
    public override void Start(ICoreAPI api_){
        api_.Network.RegisterChannel("devCheck").RegisterMessageType(typeof(DevData));
    }
    
    public override void StartServerSide(ICoreServerAPI api_){
        api = api_;
        temporalityDev = api.ModLoader.GetModSystem<TemporalityDevastationSystem>();
        tds = api.ModLoader.GetModSystem<TemporalityDevastationPlusSystem>();
        dconf = api.ModLoader.GetModSystem<DevastationConfig>();
        blockList = api.ModLoader.GetModSystem<DevastationConfig>().blockConfig.corruptBlocks;
        
        api.Event.RegisterGameTickListener(CorruptionSpread,dconf.config.growthSpeedMs);
        api.Event.RegisterGameTickListener(GrabTemporalityQueue,3000);
        api.Event.RegisterGameTickListener(AmbienceCheck,100);
        api.Event.RegisterGameTickListener(TrySpawnForPlayer,7000);
        api.Event.OnTrySpawnEntity += TrySpawnEntity;
        api.Event.PlayerJoin += PlayerJoined;
        
        api.Event.ChunkColumnLoaded += OnChunkColumnLoaded;
        api.Event.ChunkColumnUnloaded += OnChunkColumnUnloaded;
        
        serverChannel = api.Network.GetChannel("devCheck").SetMessageHandler<DevData>(ServerReceive);
    }
    
    private ICoreClientAPI capi;
    private AmbientModifier devMod = new();
    private IClientNetworkChannel clientChannel;
    private SimpleParticleProperties dustParticles;
    public override void StartClientSide(ICoreClientAPI api_){
        capi = api_;        

        devMod = new AmbientModifier(){
            FogColor = new WeightedFloatArray(new float[] { 66/255f, 45 / 255f, 25 / 255f }, 0),
            FogDensity = new WeightedFloat(0.05f, 0)
        }.EnsurePopulated();
        
        capi.Ambient.CurrentModifiers["devastatedLand"] = devMod;
        
        clientChannel = capi.Network.GetChannel("devCheck").SetMessageHandler<DevData>(ClientReceive);
        
        //i dont like setting it to 0 buuuut it needs to be or else the fog transition is ugly
        capi.Event.RegisterGameTickListener(AmbienceManager,0);
        
        //copied from source
        dustParticles = new SimpleParticleProperties(1, 1, ColorUtil.ToRgba(40, 220, 220, 220), new Vec3d(), new Vec3d(),
            new Vec3f(-0.25f, -0.25f, -0.25f), new Vec3f(0.25f, 0.25f, 0.25f), 1, 1, 0.3f, 0.3f, EnumParticleModel.Quad);
        dustParticles.MinVelocity.Set(-0.05f, -0.4f, -0.05f);
        dustParticles.AddVelocity.Set(0, 0, 0);
        dustParticles.ParticleModel = EnumParticleModel.Quad;
        dustParticles.GravityEffect = 0;
        dustParticles.MaxSize = 1f;
        dustParticles.AddPos.Set(0, 0, 0);
        dustParticles.MinSize = 0.2f;
        dustParticles.Color = ColorUtil.ColorFromRgba(75 / 4, 100 / 4, 150 / 4, 255);
        dustParticles.addLifeLength = 0;
        dustParticles.WithTerrainCollision = false;
        dustParticles.SelfPropelled = false;
        dustParticles.LifeLength = 4f;
        dustParticles.OpacityEvolve = EvolvingNatFloat.create(EnumTransformFunction.QUADRATIC, -16f);
        
        capi.Event.RegisterAsyncParticleSpawner(asyncParticleSpawn);
    }
    
    private void PlayerJoined(IServerPlayer byPlayer){
        byPlayer.Entity.Attributes.SetBool("devastationplus:inDev", false);
    }
    
    private bool TrySpawnEntity(IBlockAccessor blockAccessor, ref EntityProperties properties, Vec3d spawnPosition, long herdId){
        IServerChunk chunk = api.WorldManager.GetChunk(new BlockPos((int)spawnPosition.X,(int)spawnPosition.Y,(int)spawnPosition.Z));
        if(chunk!=null && temporalityDev.chunkCache.TryGetValue(chunk, out var d)){
            if(d.devDict.Count>minDevReq){
                return false;
            }
        }
        return true;
    }
    
    //copied from source
    private bool asyncParticleSpawn(float dt, IAsyncParticleManager manager){
        if (!inDev) return true;
        
        var plr = capi.World.Player.Entity;
        //el em ay oh
        Vec3d DevaLocationPresent = new Vec3d(plr.Pos.X,plr.Pos.Y,plr.Pos.Z);
        int EffectRadius = 200;
        
        float intensity = (float)GameMath.Clamp((1.5 - plr.Pos.DistanceTo(DevaLocationPresent) / EffectRadius)*1.5, 0, 1);
        if (intensity <= 0) return true;

        double offsetx = plr.Pos.Motion.X * 200;
        double offsetz = plr.Pos.Motion.Z * 200;

        for (int dx = -60; dx <= 60; dx++)
        {
            for (int dz = -60; dz <= 60; dz++)
            {
                var pos = plr.Pos.XYZ.Add(dx + offsetx, 0, dz + offsetz);

                float hereintensity = (float)GameMath.Clamp((1 - pos.DistanceTo(DevaLocationPresent) / EffectRadius) * 1.5, 0, 1);
                if (capi.World.Rand.NextDouble() > hereintensity * 0.015) continue;

                pos.Y = capi.World.BlockAccessor.GetRainMapHeightAt((int)pos.X, (int)pos.Z) - 8 + capi.World.Rand.NextDouble() * 25;

                Block block = capi.World.BlockAccessor.GetBlockRaw((int)pos.X, (int)pos.Y, (int)pos.Z);
                if (block.FirstCodePart() != "devastatedsoil" 
                    && block.FirstCodePart() != "devgrowth" 
                    && block.FirstCodePart() != "rottenwood"
                    && block.FirstCodePart() != "drock"
                    && block.FirstCodePart() != "metalleaves") continue;

                Vec3f velocity = DevaLocationPresent.Clone().Sub(pos.X, pos.Y, pos.Z).Normalize().Mul(2f * capi.World.Rand.NextDouble()).ToVec3f() / 2f;
                velocity.Y = 1 + Math.Max(0, 40 - pos.DistanceTo(DevaLocationPresent)) / 20.0f;

                dustParticles.MinPos = pos;
                dustParticles.MinVelocity = velocity;

                manager.Spawn(dustParticles);
            }
        }

        return true;
    }
    
    //putting this here cuz why not, maybe il need it later
    private void ServerReceive(IServerPlayer player, DevData pack){
        
    }
    
    private bool inDev;
    private void ClientReceive(DevData pack){
        inDev=pack.inDev;
    }
    
    //stolen from dotnet runtime because ??? i guess it doesnt exist normally
    //il move this to another file later if i need to import more math crap
    private double Lerp(double value1, double value2, double amount) => MultiplyAddEstimate(value1, 1.0 - amount, value2 * amount);
    public static double MultiplyAddEstimate(double left, double right, double addend)
    {
        return (left * right) + addend;
    }
    
    
    AssetLocation baseLayerMloc = new AssetLocation("game","music/devastation-baselayer.ogg");
    MusicTrack track;
    bool wasStopped = true;
    bool wasStarted;
    float priority = 4.5f;
    float fadeInDuration = 2f;
    bool nowFadingOut;
    long startLoadingMs;
    long handlerId;
    
    private void AmbienceManager(float dt){
        if(!inDev){
            devMod.FogColor.Weight = (float)Lerp(devMod.FogColor.Weight,0,dt);
            devMod.FogDensity.Weight = (float)Lerp(devMod.FogDensity.Weight,0,dt);
            devMod.FogDensity.Value = (float)Lerp(devMod.FogDensity.Value,0,dt);
            
            if(!wasStopped){
                StopMusic();
            }
        }else{
            devMod.FogColor.Weight = 1f;
            devMod.FogDensity.Value = (float)Lerp(devMod.FogDensity.Value,0.05,dt);
            devMod.FogDensity.Weight = 1f;
            
            if(!wasStarted){
                StartMusic();
            }
        }
    }
    
    private void StopMusic(){
        if (capi == null) return;

        if (handlerId != 0)
        {
            capi.Event.UnregisterCallback(handlerId);
            return;
        }
        if (track?.Sound != null) nowFadingOut = true;
        track?.FadeOut(3, () =>
        {
            nowFadingOut = false;
            var trackTmp = track;  // we need a further track==null test as this lambda expression will not be processed until some time later (LoadedSound.cs line 669 enqueues it as a main thread task). By that time, track could be null. Use of the local variable guards against race conditions, in case something other than the main thread set this track to null
            if (trackTmp != null) trackTmp.ForceActive = false;
            track = null;
        });
        
        wasStarted = false;
        wasStopped = true;
    }

    private void StartMusic(){
        if(capi==null){return;}
        if (nowFadingOut && track?.Sound != null)
        {
            track.Sound.FadeIn(1, null); // FadeIn will cancel the FadeOut
            nowFadingOut = false;
            return;
        }
        if (track?.loading==true || track?.Sound?.IsPlaying==true)
        {
            return;
        }
        
        nowFadingOut = false;

        startLoadingMs = capi.World.ElapsedMilliseconds;
        track = capi.StartTrack(baseLayerMloc, 99f, EnumSoundType.Music, onTrackLoaded);
        track.ForceActive = true;
        track.Priority = priority;
        wasStarted = true;
        wasStopped = false;
    }
    

    private void onTrackLoaded(ILoadedSound sound)
    {
        if (track == null)
        {
            sound?.Dispose();
            return; 
        }
        if (sound == null) return;

        track.Sound = sound;
        track.Sound.SetLooping(true);

        // Needed so that the music engine does not dispose the sound
        track.ManualDispose = true;

        long longMsPassed = capi.World.ElapsedMilliseconds - startLoadingMs;
        handlerId = capi.Event.RegisterCallback((dt) => {
            if (sound.IsDisposed) { return; }
            sound.Start();
            sound.FadeIn(fadeInDuration, null);
            track.loading = false;                
            handlerId = 0;
        }, (int)Math.Max(0, 500 - longMsPassed), true);
    }
    
    CollisionTester collisionTester = new CollisionTester();
    private void TrySpawnForPlayer(float dt){
        foreach(IPlayer player in api.World.AllOnlinePlayers){
            if(player.Entity.Attributes.GetBool("devastationplus:inDev")){
                for(int i=0; i<api.World.Rand.Next(2,5); i++){
                    SpawningAttempt(player);
                }
            }
        }
    }
    
    private void SpawningAttempt(IPlayer player){
        int rng = api.World.Rand.Next(0,1);
        ModSystemDevastationEffects msde = api.ModLoader.GetModSystem<ModSystemDevastationEffects>();
        if(rng==0 && msde!=null && msde.mobConfig!=null){
            
            //copied from source
            var part = api.ModLoader.GetModSystem<EntityPartitioning>();
            Dictionary<string, int> spawnCountsByGroup = new Dictionary<string, int>();
            Vec3d spawnPos = new Vec3d();
            BlockPos spawnPosi = new BlockPos(Dimensions.NormalWorld);
            int range = 30;
            var rnd = api.World.Rand;

            var plrPos = player.Entity.Pos.XYZ;
            part.WalkEntities(plrPos, range + 15, (e) =>
            {
                foreach (var vg in msde.mobConfig.VariantGroups)
                {
                    if (vg.Value.Contains(e.Code))
                    {
                        spawnCountsByGroup.TryGetValue(vg.Key, out int cnt);
                        spawnCountsByGroup[vg.Key] = cnt + 1;
                        break;
                    }
                }
                return true;
            }, EnumEntitySearchType.Creatures);

            var keys = msde.mobConfig.VariantGroups.Keys.ToArray().Shuffle(rnd);
            float spawnCapMul = 1 + Math.Max(0, (api.World.AllOnlinePlayers.Length-1) * api.Server.Config.SpawnCapPlayerScaling);

            foreach (var groupcode in keys)
            {
                float allowedCount = spawnCapMul * msde.mobConfig.Quantities[groupcode];
                spawnCountsByGroup.TryGetValue(groupcode, out int nowCount);

                if (nowCount < allowedCount)
                {
                    var variantGroup = msde.mobConfig.ResolvedVariantGroups[groupcode];
                    int tries = 15;
                    while (tries-- > 0)
                    {
                        double typernd = api.World.Rand.NextDouble() * variantGroup.Length;
                        int index = GameMath.RoundRandom(api.World.Rand, (float)typernd);
                        var type = variantGroup[GameMath.Clamp(index, 0, variantGroup.Length - 1)];

                        int mindist = 10;

                        int rndx = (mindist + rnd.Next(range - 10)) * (1 - 2 * rnd.Next(2));
                        int rndy = (rnd.Next(range - 10)) * (1 - 2 * rnd.Next(2));
                        int rndz = (mindist + rnd.Next(range - 10)) * (1 - 2 * rnd.Next(2));

                        spawnPos.Set((int)plrPos.X + rndx + 0.5, (int)plrPos.Y + rndy + 0.001, (int)plrPos.Z + rndz + 0.5);
                        spawnPosi.Set((int)spawnPos.X, (int)spawnPos.Y, (int)spawnPos.Z);

                        while (spawnPos.Y > 0)
                        {
                            var collBoxes = api.World.BlockAccessor.GetBlockBelow(spawnPosi)?.GetCollisionBoxes(api.World.BlockAccessor, spawnPosi);
                            if (collBoxes != null && collBoxes.Length > 0) break;
                            spawnPosi.Y--;
                            spawnPos.Y--;
                        }

                        if (!api.World.BlockAccessor.IsValidPos(spawnPosi)) continue;
                        Cuboidf collisionBox = type.SpawnCollisionBox.OmniNotDownGrowBy(0.1f);
                        if (collisionTester.IsColliding(api.World.BlockAccessor, collisionBox, spawnPos, false)) continue;

                        DoSpawn(type, spawnPos);
                        return;
                    }
                }
            }
        }
    }
    
    private void DoSpawn(EntityProperties entityType, Vec3d spawnPosition)
    {
        Entity entity = api.ClassRegistry.CreateEntity(entityType);
        entity.Pos.SetPosWithDimension(spawnPosition);
        entity.PositionBeforeFalling.Set(entity.Pos.X, entity.Pos.Y, entity.Pos.Z);

        entity.Pos.SetYaw((float)api.World.Rand.NextDouble() * GameMath.TWOPI);
        entity.Attributes.SetString("origin", "devastation");
        api.World.SpawnEntity(entity);
        entity.Attributes.SetBool("ignoreDaylightFlee", true);
    }
    
    
    //this is pretty awful, in my defense i forgot watchedattributes could have just been used to make this way simpler.
    //i mean, it still works so im not going to change it unless i need to.
    private void AmbienceCheck(float dt){
        foreach(IPlayer plr in api.World.AllOnlinePlayers){
            if(plr.Entity.Attributes.GetBool("devastationplus:inDev") && Prevented(new Vec3d(plr.Entity.Pos.X,plr.Entity.Pos.Y,plr.Entity.Pos.Z))){
                NotInDev(plr);
                continue;
            }
            
            for(int i=-2; i<=2; i++){
                int ex = (int)plr.Entity.Pos.Y + i*32;
                IServerChunk chunk = api.WorldManager.GetChunk(new BlockPos((int)plr.Entity.Pos.X,ex,(int)plr.Entity.Pos.Z));
                if(chunk==null || (int)plr.Entity.Pos.Y>api.World.SeaLevel+maxGrowthHeight){
                    if(plr.Entity.Attributes.GetBool("devastationplus:inDev")){
                        NotInDev(plr);
                        break;
                    }
                }
                
                DevastationChunkData d = null;
                if(!Prevented(new Vec3d(plr.Entity.Pos.X,plr.Entity.Pos.Y,plr.Entity.Pos.Z)) && (int)plr.Entity.Pos.Y<api.World.SeaLevel+maxGrowthHeight && chunk!=null && temporalityDev.chunkCache.TryGetValue(chunk, out d)){
                    if(d.devDict.Count>minDevReq && !plr.Entity.Attributes.GetBool("devastationplus:inDev")){
                        serverChannel.SendPacket(new DevData(){
                            inDev = true
                        }, plr as IServerPlayer);
                        plr.Entity.Attributes.SetBool("devastationplus:inDev", true);
                        break;
                    }
                    
                    if(d.devDict.Count>minDevReq && plr.Entity.Attributes.GetBool("devastationplus:inDev")){
                        break;
                    }
                }
                
                if(i==2 && plr.Entity.Attributes.GetBool("devastationplus:inDev")){
                    NotInDev(plr);
                }
            }
        }
    }
    
    private void NotInDev(IPlayer plr){
        plr.Entity.Attributes.SetBool("devastationplus:inDev", false);
        serverChannel.SendPacket(new DevData(){
            inDev = false
        }, plr as IServerPlayer);
    }
    
    private void GrabTemporalityQueue(float dt){
         foreach(Vec3d pos in tds.listQueue.ToArray()){
            blockQueue.Add(pos);
            tds.listQueue.Remove(pos);
         }
    }
    
    private void OnChunkColumnUnloaded(Vec3i chunkCoord){
        for(int y=0; y<api.World.BlockAccessor.MapSizeY; y+=api.World.BlockAccessor.ChunkSize){
            IServerChunk chunk = api.WorldManager.GetChunk(new BlockPos(chunkCoord.X,y,chunkCoord.Z));
            if(chunk==null){continue;}
            if(temporalityDev.chunkCache.TryGetValue(chunk, out var d)){
                foreach(BlockPos p in d.devDict.Keys){
                    blockQueue.Remove(new Vec3d(p.X,p.Y,p.Z));
                }
            }
        }
    }
    
    private void OnChunkColumnLoaded(Vec2i chunkCoord, IWorldChunk[] chunks){
        foreach(IWorldChunk worldChunk in chunks){
            if(worldChunk is not IServerChunk chunk){continue;}
            if(!temporalityDev.chunkCache.TryGetValue(chunk,out DevastationChunkData d)){continue;}
            
            foreach(BlockPos pos in d.devDict.Keys){
                if(d.devDict[pos].edge){
                    blockQueue.Add(new Vec3d(pos.X,pos.Y,pos.Z));
                }
            }
        }
        //api.Logger.Notification(blockQueue.Count.ToString());
    }
    
    public void CorruptionSpread(float dt){
        if(!api.ModLoader.GetModSystem<WorldStateSystem>().worldState.canSpread){return;}
        int nu = blockQueue.Count;
        if(nu<=0){return;}
        
        //api.Logger.Notification(blockQueue.Count.ToString());
        
        foreach(Vec3d pos in blockQueue.ToArray()){
            Entity plyr = api?.World?.NearestPlayer(pos.X,pos.Y,pos.Z)?.Entity;
            if(plyr==null){return;}
            if(plyr.Pos.XYZ.DistanceTo(pos)>3000){
                blockQueue.Remove(pos);
            }
            if(blockQueue.Count<=0){return;}
        }
        
        for(int i=0; i<Math.Min(nu,dconf.config.growthMaxUpdates); i++){
            Vec3d pos = new();
            IServerChunk chh = null;

            Vec3d pos1 = blockQueue.ElementAt(api.World.Rand.Next(blockQueue.Count));
            Vec3d pos2 = blockQueue.ElementAt(api.World.Rand.Next(blockQueue.Count));
            Entity plyr = api.World.NearestPlayer(pos1.X,pos1.Y,pos1.Z)?.Entity;
            float pn1 = plyr.Pos.XYZ.DistanceTo(pos1);
            float pn2 = plyr.Pos.XYZ.DistanceTo(pos2);
        
            
            if(pn1<pn2){
                pos = pos1;
            }else if(pn2<pn1){
                pos = pos2;
            }else if(pn1==pn2){
                pos = pos1;
            }
            
            chh = api.WorldManager.GetChunk(new BlockPos((int)pos.X,(int)pos.Y,(int)pos.Z));
            if(chh==null){
                blockQueue.Remove(pos);
                continue;
            }

            if(!temporalityDev.chunkCache.TryGetValue(chh,out DevastationChunkData data)){
                blockQueue.Remove(pos);
                continue;
            }
            
            if(!data.devDict.TryGetValue(new BlockPos((int)pos.X,(int)pos.Y,(int)pos.Z),out DevastationData dd)){
                blockQueue.Remove(pos);
                continue;
            }
            
            foreach(BlockFacing facing in BlockFacing.ALLFACES){
                BlockPos newp = new BlockPos((int)pos.X,(int)pos.Y,(int)pos.Z).AddCopy(facing);
                if(!blockQueue.Contains(new Vec3d((int)newp.X,(int)newp.Y,(int)newp.Z)) && api.WorldManager.GetChunk(newp)!=null && api.World.BlockAccessor.GetBlock(newp).Id!=0){
                    if(CorruptBlock(api.World,newp)){
                        blockQueue.Add(new Vec3d((int)newp.X,(int)newp.Y,(int)newp.Z));
                    }
                }
            }
            
            dd.edge = false;
            chh.MarkModified();
            blockQueue.Remove(pos);
        }
    }
    
    public bool Prevented(Vec3d pos){
        foreach(Preventation prev in preventList){
            if(pos.DistanceTo(prev.pos)<=prev.size){
                return true;
            }
        }
        return false;
    }
    
    public bool UncorruptBlock(BlockPos pos){
        IServerChunk chunk = api.WorldManager.GetChunk(pos);
        if(chunk==null){
            return false;
        }
        
        if(temporalityDev.chunkCache.TryGetValue(chunk,out var d)){
            if(d.devDict.TryGetValue(pos,out DevastationData dat)){
                api.World.BlockAccessor.SetBlock(dat.blockToBecome,pos);
                d.devDict.Remove(pos);
                Vec3d pp = new Vec3d(pos.X,pos.Y,pos.Z);
                if(blockQueue.Contains(pp)){
                    blockQueue.Remove(pp);
                }
                
                foreach(BlockFacing facing in BlockFacing.ALLFACES){
                    BlockPos pop = new BlockPos((int)pos.X,(int)pos.Y,(int)pos.Z).AddCopy(facing);
                    if(d.devDict.TryGetValue(pop,out var dd)){
                        dd.edge=true;
                        blockQueue.Add(pop.ToVec3d());
                    }
                }
                
                chunk.MarkModified();
                return true;
            }
        }
        
        return false;
    }
    
    public bool CorruptBlock(IWorldAccessor world, BlockPos pos){
        if(pos.Y<api.World.SeaLevel+minGrowthHeight || pos.Y>api.World.SeaLevel+maxGrowthHeight){return false;}
        var gen = api.ModLoader.GetModSystem<GenStoryStructures>();
        if(gen!=null){
            var locationL = gen.Structures.Get("lazaret");
            var locationV = gen.Structures.Get("village");
            var locationT = gen.Structures.Get("tobiascave");
            var locationRA = gen.Structures.Get("resonancearchive");
            
            int maxDist = 150;
            
            //if they add more story locations il make this a loop
            if(locationL!=null && locationL.CenterPos.DistanceTo(pos)<maxDist){
                return false;
            }
            if(locationV!=null && locationV.CenterPos.DistanceTo(pos)<maxDist){
                return false;
            }
            if(locationT!=null && locationT.CenterPos.DistanceTo(pos)<maxDist){
                return false;
            }
            if(locationRA!=null && locationRA.CenterPos.DistanceTo(pos)<maxDist){
                return false;
            }
        }
        
        if(Prevented(new Vec3d(pos.X,pos.Y,pos.Z))){
            return false;
        }
        
        IServerChunk chunk = api.WorldManager.GetChunk(pos);
        if(chunk==null){
            return false;
        }
        Block block = world.BlockAccessor.GetBlock(pos);
        if(block.Id!=0){
            int toSet = 0;
            int toBecome = 0;
            
            if(!blockList.TryGetValue(block.Code.Path.Split("-")[0], out BlockDevastation listData)){
                return false;
            }
            
            toSet=world.GetBlock(new AssetLocation(listData.setBlockNamespace,listData.setBlock)).Id;
            if(listData.reversionBlock!=""){
                toBecome=world.GetBlock(new AssetLocation(listData.reversionBlockNamespace,listData.reversionBlock)).Id;
            }else{
                toBecome=block.Id;
            }
            
            temporalityDev.AddDevastationToChunk(toSet,pos,0,toBecome,0);
            
            if(temporalityDev.chunkCache.TryGetValue(chunk,out DevastationChunkData data)){
                if(data.devDict.TryGetValue(pos,out DevastationData dd)){
                   dd.edge=true;
                   chunk.MarkModified();
                }
            }
            return true;
        }
        return false;
    }
    
    [HarmonyPatch(typeof(Vintagestory.GameContent.SystemTemporalStability), "GetTemporalStability", new Type[] {typeof(double), typeof(double), typeof(double)})]
    public class TemporalStabilityPatch {
        public static void Postfix(Vintagestory.GameContent.SystemTemporalStability __instance, ref float __result, ref double x, ref double y, ref double z) {
            for(int i=-2; i<=2; i++){
                int ex = i*16;
                IServerChunk chunk = api.WorldManager.GetChunk(new BlockPos((int)x,(int)y + ex,(int)z));
                if(chunk==null || !(bool)api.World.Config["temporalStability"].GetValue() || y+ex<api.World.SeaLevel-16){continue;}
                if(api.ModLoader.GetModSystem<TemporalityDevastationSystem>().chunkCache.TryGetValue(chunk, out var d) && y<api.World.SeaLevel+maxGrowthHeight){
                    if(d.stability!=255){
                        __result = d.stability;
                        break;
                    }
                }
            }
        }
    }
}
