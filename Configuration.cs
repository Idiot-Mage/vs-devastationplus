using Vintagestory.API.Client;
using Vintagestory.API.Server;
using Vintagestory.API.Config;
using Vintagestory.API.Common;
using System;
using System.Collections.Generic;

namespace DevastationPlus;

public class DevastationConfig : ModSystem{
    private static int actualConfigVers = 1;
    public class DevaConf{
        public int configVersion = actualConfigVers;
        public int growthSpeedMs = 5000;
        public int growthMaxUpdates = 500;
        public int scenario = 1;
        public int graceDays = 5;
    }
    
    private static int actualBlockConfVers = 1;
    public class DevaBlockConf{
        public int blockConfVersion = actualBlockConfVers;
        public Dictionary<string,BlockDevastation> corruptBlocks = new Dictionary<string,BlockDevastation>(){
            {
                "soil",
                new BlockDevastation{
                    setBlock = "devastatedsoil-0",
                    setBlockNamespace = "game",
                    reversionBlock = "soil-verylow-none",
                    reversionBlockNamespace = "game"
                }
            },
            {
                "forestfloor",
                new BlockDevastation{
                    setBlock = "devastatedsoil-0",
                    setBlockNamespace = "game",
                    reversionBlock = "soil-verylow-none",
                    reversionBlockNamespace = "game"
                }
            },
            {
                "peat",
                new BlockDevastation{
                    setBlock = "devastatedsoil-0",
                    setBlockNamespace = "game",
                    reversionBlock = "soil-verylow-none",
                    reversionBlockNamespace = "game"
                }
            },
            {
                "farmland",
                new BlockDevastation{
                    setBlock = "devastatedsoil-0",
                    setBlockNamespace = "game",
                    reversionBlock = "soil-verylow-none",
                    reversionBlockNamespace = "game"
                }
            },
            {
                "tallgrass",
                new BlockDevastation{
                    setBlock = "devastationgrowth-normal",
                    setBlockNamespace = "game",
                    reversionBlock = "air",
                    reversionBlockNamespace = "game"
                }
            },
            {
                "rock",
                new BlockDevastation{
                    setBlock = "drock",
                    setBlockNamespace = "game",
                    reversionBlock = "",
                    reversionBlockNamespace = ""
                }
            },
            {
                "smallberrybush",
                new BlockDevastation{
                    setBlock = "devgrowth-bush",
                    setBlockNamespace = "game",
                    reversionBlock = "leavesbranchy-grown-oak",
                    reversionBlockNamespace = "game"
                }
            },
            {
                "largeberrybush",
                new BlockDevastation{
                    setBlock = "devgrowth-bush",
                    setBlockNamespace = "game",
                    reversionBlock = "leavesbranchy-grown-oak",
                    reversionBlockNamespace = "game"
                }
            },
            {
                "bigberrybush",
                new BlockDevastation{
                    setBlock = "devgrowth-bush",
                    setBlockNamespace = "game",
                    reversionBlock = "leavesbranchy-grown-oak",
                    reversionBlockNamespace = "game"
                }
            },
            {
                "fruiting",
                new BlockDevastation{
                    setBlock = "devgrowth-bush",
                    setBlockNamespace = "game",
                    reversionBlock = "leavesbranchy-grown-oak",
                    reversionBlockNamespace = "game"
                }
            },
            {
                "fruitingbush",
                new BlockDevastation{
                    setBlock = "devgrowth-bush",
                    setBlockNamespace = "game",
                    reversionBlock = "leavesbranchy-grown-oak",
                    reversionBlockNamespace = "game"
                }
            },
            {
                "flower",
                new BlockDevastation{
                    setBlock = "devgrowth-shard",
                    setBlockNamespace = "game",
                    reversionBlock = "air",
                    reversionBlockNamespace = "game"
                }
            },
            {
                "crop",
                new BlockDevastation{
                    setBlock = "riftbloom",
                    setBlockNamespace = "temporalityplus",
                    reversionBlock = "air",
                    reversionBlockNamespace = "game"
                }
            },
            {
                "fern",
                new BlockDevastation{
                    setBlock = "devgrowth-thorns",
                    setBlockNamespace = "game",
                    reversionBlock = "air",
                    reversionBlockNamespace = "game"
                }
            },
            {
                "leavesbranchy",
                new BlockDevastation{
                    setBlock = "metalleaves",
                    setBlockNamespace = "devastationplus",
                    reversionBlock = "",
                    reversionBlockNamespace = ""
                }
            },
            {
                "leaves",
                new BlockDevastation{
                    setBlock = "metalleaves",
                    setBlockNamespace = "devastationplus",
                    reversionBlock = "",
                    reversionBlockNamespace = ""
                }
            },
            {
                "gravel",
                new BlockDevastation{
                    setBlock = "devastatedsoil-1",
                    setBlockNamespace = "game",
                    reversionBlock = "",
                    reversionBlockNamespace = ""
                }
            },
            {
                "muddygravel",
                new BlockDevastation{
                    setBlock = "devastatedsoil-1",
                    setBlockNamespace = "game",
                    reversionBlock = "",
                    reversionBlockNamespace = ""
                }
            },
            {
                "sand",
                new BlockDevastation{
                    setBlock = "devastatedsoil-2",
                    setBlockNamespace = "game",
                    reversionBlock = "",
                    reversionBlockNamespace = ""
                }
            },
            {
                "log",
                new BlockDevastation{
                    setBlock = "rottenwood",
                    setBlockNamespace = "devastationplus",
                    reversionBlock = "",
                    reversionBlockNamespace = ""
                }
            },
            {
                "loosestones",
                new BlockDevastation{
                    setBlock = "devgrowth-shard",
                    setBlockNamespace = "game",
                    reversionBlock = "",
                    reversionBlockNamespace = ""
                }
            },
            {
                "wildvine",
                new BlockDevastation{
                    setBlock = "devgrowth-thorns",
                    setBlockNamespace = "game",
                    reversionBlock = "",
                    reversionBlockNamespace = ""
                }
            },
            {
                "tallplant",
                new BlockDevastation{
                    setBlock = "devgrowth-shrike",
                    setBlockNamespace = "game",
                    reversionBlock = "",
                    reversionBlockNamespace = ""
                }
            },
            {
                "aquatic",
                new BlockDevastation{
                    setBlock = "devgrowth-shrike",
                    setBlockNamespace = "game",
                    reversionBlock = "",
                    reversionBlockNamespace = ""
                }
            },
            {
                "rawclay",
                new BlockDevastation{
                    setBlock = "devastatedsoil-10",
                    setBlockNamespace = "game",
                    reversionBlock = "",
                    reversionBlockNamespace = ""
                }
            },
            {
                "bamboo",
                new BlockDevastation{
                    setBlock = "devgrowth-thorns",
                    setBlockNamespace = "game",
                    reversionBlock = "",
                    reversionBlockNamespace = "game"
                }
            },
            {
                "bambooleaves",
                new BlockDevastation{
                    setBlock = "devgrowth-shard",
                    setBlockNamespace = "game",
                    reversionBlock = "",
                    reversionBlockNamespace = "game"
                }
            },
        };
    }
    
    public DevaConf config;
    public DevaBlockConf blockConfig;
    
    public override void Start(ICoreAPI api){
        try{
            config = api.LoadModConfig<DevaConf>("DevastationPlusConfig.json");
            if(config==null){
                config = new();
            }else if(config.configVersion!=actualConfigVers){
                Mod.Logger.Error("Devastation+ config out of date! Config will be regenerated and values restored to default.");
                config = new();
            }
            api.StoreModConfig<DevaConf>(config,"DevastationPlusConfig.json");
        }catch(Exception e){
            Mod.Logger.Error("Couldnt load Devastation+ config. Will use default values.");
            Mod.Logger.Error(e);
            config = new();
        }
        
        try{
            blockConfig = api.LoadModConfig<DevaBlockConf>("DevastationPlusBlockConfig.json");
            if(blockConfig==null){
                blockConfig = new();
            }else if(blockConfig.blockConfVersion!=actualBlockConfVers){
                Mod.Logger.Error("Devastation+ block list out of date! List will be regenerated and values restored to default.");
                blockConfig = new();
            }
            api.StoreModConfig<DevaBlockConf>(blockConfig,"DevastationPlusBlockConfig.json");
        }catch(Exception e){
            Mod.Logger.Error("Couldnt load Devastation+ block lists. Will use default values.");
            Mod.Logger.Error(e);
            blockConfig = new();
        }

    }
}
