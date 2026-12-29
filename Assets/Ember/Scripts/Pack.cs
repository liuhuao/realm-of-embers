using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ember
{
    public sealed class Pack
    {
        public enum Slot { Weapon, Helm, Chest, Feet, Charm }
        public sealed class Item
        {
            public readonly string Name, Model;
            public readonly Slot Place;
            public readonly int Attack, Health;
            public readonly float Speed;
            public GameObject Drop;
            public bool Owned;
            public string Stats => $"攻击 +{Attack}     生命 +{Health}     移速 +{Speed:0.0}";

            public Item(string name,string model,Slot slot,int attack=0,int health=0,float speed=0)
            {
                Name=name;
                Model=model;
                Place=slot;
                Attack=attack;
                Health=health;
                Speed=speed;
            }
        }

        public readonly Item[] Items = {
            new("星辉剑","Starblade",Slot.Weapon),
            new("逐风弓","Longbow",Slot.Weapon),
            new("潮汐杖","Staff",Slot.Weapon),
            new("赤羽冠","Crown",Slot.Helm,4),
            new("苍铁盔","Visor",Slot.Helm,0,18),
            new("绯红战甲","Mantle",Slot.Chest,5,8),
            new("守誓重甲","Cuirass",Slot.Chest,0,35),
            new("流风靴","Greave",Slot.Feet,0,0,.8f),
            new("焰心石","Ember",Slot.Charm,7),
            new("露华石","Dew",Slot.Charm,0,12,.5f)
        };
        readonly Item[] worn = new Item[5];
        readonly Dictionary<Item,List<GameObject>> visuals = new();
        readonly Encounter game;
        public int Weapon { get; private set; }
        public int Attack { get; private set; }
        public float Speed { get; private set; }
        public Item Equipped(Item item) => worn[(int)item.Place];
        public Item Nearby
        {
            get
            {
                foreach (var item in Items)
                    if (item.Drop && Vector3.Distance(game.player.Position,item.Drop.transform.position)<2.3f &&
                        Field.Clear(game.player.Position,item.Drop.transform.position)) return item;
                return null;
            }
        }

        static GameObject Spawn(string model,Transform parent)
        {
            var mount=new GameObject(model);
            mount.transform.SetParent(parent,false);
            Object.Instantiate(Resources.Load<GameObject>(model),mount.transform,false);
            return mount;
        }

        public Pack(Encounter owner)
        {
            game=owner;
            var hero=game.player;
            var bones=hero.body.GetComponentsInChildren<Transform>();
            visuals[Items[0]]=new List<GameObject>{hero.weapon.GetComponentInChildren<MeshFilter>().gameObject};
            for (int i=1;i<Items.Length;i++)
            {
                var item=Items[i];
                visuals[item]=new List<GameObject>();
                void Attach(string name)
                {
                    var bone=bones.Single(b=>b.name==name);
                    var model=Spawn(item.Model,bone);
                    model.transform.rotation=hero.transform.rotation;
                    model.transform.localScale=Vector3.one/bone.lossyScale.x;
                    visuals[item].Add(model);
                }
                switch (item.Place)
                {
                    case Slot.Weapon: visuals[item].Add(Spawn(item.Model,hero.weapon)); break;
                    case Slot.Helm: Attach("Head"); break;
                    case Slot.Chest: Attach("Spine"); break;
                    case Slot.Feet: Attach("ShinL"); Attach("ShinR"); break;
                    case Slot.Charm: Attach("Cloak"); break;
                }
                foreach (var model in visuals[item]) model.SetActive(false);
            }
            Items[0].Owned=true;
            Equip(Items[0]);
            Drop(1,hero.Position+new Vector3(-.95f,0,1));
            Drop(2,hero.Position+new Vector3(.95f,0,1));
        }

        void Drop(int index,Vector3 position)
        {
            var item=Items[index];
            if (item.Owned || item.Drop) return;
            item.Drop=Spawn("Loot",game.field.transform);
            item.Drop.transform.position=position;
        }

        public void Reward(Raider foe)
        {
            int index=foe.Unit.elite ? 7 : 3+game.enemies.Where(e=>!e.Unit.elite).TakeWhile(e=>e!=foe).Count();
            Drop(index,foe.Unit.Position);
            if (index==7 || index==3)
            {
                var extra=foe.Unit.Position+Vector3.right*.5f;
                Drop(index==7 ? 9 : 8,Field.Clear(foe.Unit.Position,extra) ? extra : foe.Unit.Position);
            }
        }

        public void Collect()
        {
            var item=Nearby;
            if (item==null) return;
            Object.Destroy(item.Drop);
            item.Drop=null;
            item.Owned=true;
            game.hud.Notice("获得 "+item.Name+"    /    B 装备");
        }

        public void Equip(Item item)
        {
            if (!item.Owned || game.Blade.Action!=BladeState.Phase.Free || !game.player.Alive) return;
            var old=Equipped(item);
            if (old==item && item.Place==Slot.Weapon) return;
            if (old!=null) foreach (var model in visuals[old]) model.SetActive(false);
            worn[(int)item.Place]=old==item ? null : item;
            if (old!=item) foreach (var model in visuals[item]) model.SetActive(true);
            Weapon=System.Array.IndexOf(Items,worn[0]);
            game.player.WeaponType=Weapon;
            Attack=0;
            Speed=0;
            int hp=game.rules.health;
            foreach (var gear in worn)
            {
                if (gear==null) continue;
                Attack+=gear.Attack;
                Speed+=gear.Speed;
                hp+=gear.Health;
            }
            game.player.SetHealthLimit(hp);
        }
    }
}
