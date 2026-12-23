using System;
using System.Collections.Generic;

namespace ComboDemo.TowerDefense
{
    public enum HeroRole
    {
        Warrior,
        Shooter,
        Poison,
        Mage,
        Summoner,
        Controller,
        Support
    }

    public enum HeroTrait
    {
        None,
        Power,
        Haste,
        Scope,
        Critical,
        Bounty
    }

    public enum EnemyKind
    {
        Grunt,
        Runner,
        Tank,
        Boss
    }

    public enum BattleState
    {
        Ready,
        Running,
        Won,
        Lost
    }

    public sealed class HeroDefinition
    {
        public string Id { get; private set; }
        public string Name { get; private set; }
        public HeroRole Role { get; private set; }
        public string SkillName { get; private set; }
        public string SkillDescription { get; private set; }
        public float BaseDamage { get; private set; }
        public float AttackInterval { get; private set; }
        public float Range { get; private set; }
        public float SkillCooldown { get; private set; }

        public HeroDefinition(string id, string name, HeroRole role, string skillName,
            string skillDescription, float baseDamage, float attackInterval, float range, float skillCooldown,
            int artIndex = -1)
        {
            Id = id;
            Name = name;
            Role = role;
            SkillName = skillName;
            SkillDescription = skillDescription;
            BaseDamage = baseDamage;
            AttackInterval = attackInterval;
            Range = range;
            SkillCooldown = skillCooldown;
            ArtIndex = artIndex;
        }

        public int ArtIndex { get; private set; }
    }

    public sealed class HeroUnit
    {
        public int InstanceId { get; private set; }
        public HeroDefinition Definition { get; private set; }
        public int Star { get; set; }
        public HeroTrait Trait { get; set; }
        public int Slot { get; set; }
        public float AttackTimer { get; set; }
        public float SkillTimer { get; set; }
        public float BuffTimer { get; set; }

        public HeroUnit(int instanceId, HeroDefinition definition, int star, HeroTrait trait, int slot)
        {
            InstanceId = instanceId;
            Definition = definition;
            Star = star;
            Trait = trait;
            Slot = slot;
        }

        public float Damage
        {
            get
            {
                var starScale = 1f + (Star - 1) * 0.9f;
                var traitScale = Trait == HeroTrait.Power ? 1.25f : 1f;
                return Definition.BaseDamage * starScale * traitScale;
            }
        }

        public float AttackInterval
        {
            get
            {
                var starScale = 1f - (Star - 1) * 0.05f;
                var traitScale = Trait == HeroTrait.Haste ? 0.8f : 1f;
                return Math.Max(0.18f, Definition.AttackInterval * starScale * traitScale);
            }
        }

        public float Range
        {
            get { return Definition.Range + (Trait == HeroTrait.Scope ? 12f : 0f); }
        }

        public float Cooldown
        {
            get { return Math.Max(5f, Definition.SkillCooldown * (1f - (Star - 1) * 0.08f)); }
        }

        public float CritChance
        {
            get { return Trait == HeroTrait.Critical ? 0.3f : 0.05f; }
        }

        public int SellPrice
        {
            get { return 15 + Star * 15; }
        }
    }

    public sealed class EnemyUnit
    {
        public int Id { get; private set; }
        public EnemyKind Kind { get; private set; }
        public int Lane { get; private set; }
        public float Position { get; set; }
        public float MaxHp { get; private set; }
        public float Hp { get; set; }
        public float Speed { get; private set; }
        public int BaseDamage { get; private set; }
        public int Reward { get; private set; }
        public float FreezeTimer { get; set; }
        public float SlowTimer { get; set; }
        public float PoisonTimer { get; set; }
        public float PoisonDps { get; set; }

        public EnemyUnit(int id, EnemyKind kind, int lane, float maxHp, float speed, int baseDamage, int reward)
        {
            Id = id;
            Kind = kind;
            Lane = lane;
            Position = 105f;
            MaxHp = maxHp;
            Hp = maxHp;
            Speed = speed;
            BaseDamage = baseDamage;
            Reward = reward;
        }
    }

    public static class HeroCatalog
    {
        private static readonly List<HeroDefinition> Items = new List<HeroDefinition>();

        static HeroCatalog()
        {
            Add("白蛇", HeroRole.Poison, "蛇影毒雾");
            Add("洛姬", HeroRole.Support, "同心链接");
            Add("雷神", HeroRole.Mage, "雷光裁决");
            Add("死亡骑士", HeroRole.Summoner, "亡者大军");
            Add("孙悟空", HeroRole.Warrior, "齐天棍影");
            Add("帝斯拉", HeroRole.Mage, "远古猎食");
            Add("妲己", HeroRole.Controller, "魅惑花舞");
            Add("毒液", HeroRole.Poison, "剧毒寄生");
            Add("剑仙", HeroRole.Shooter, "万剑归宗");
            Add("天使", HeroRole.Support, "圣光庇护");
            Add("黑百合", HeroRole.Poison, "剧毒蛛跃");
            Add("哪吒", HeroRole.Warrior, "风火轮");
            Add("钢铁汪", HeroRole.Shooter, "歼灭星炮");
            Add("暴风", HeroRole.Mage, "终焉风狱");
            Add("雪姬", HeroRole.Controller, "冰雪凤鸣");
            Add("赵云", HeroRole.Warrior, "银龙赤心");
            Add("海王", HeroRole.Summoner, "史前巨物");
            Add("剑圣", HeroRole.Warrior, "无敌斩");
            Add("安妮", HeroRole.Summoner, "装甲巨熊");
            Add("河掌柜", HeroRole.Poison, "河豚盛宴");
            Add("火箭", HeroRole.Shooter, "无限火力");
            Add("美人鱼", HeroRole.Support, "圣泉爆发");
            Add("闪电之子", HeroRole.Mage, "霹雳电球");
            Add("火焰法师", HeroRole.Mage, "火焰爆发");
            Add("骑士", HeroRole.Warrior, "连环飞斧");
            Add("蘑菇头", HeroRole.Poison, "毒蘑菇");
            Add("地鼠", HeroRole.Controller, "终极头槌");
            Add("卡卡", HeroRole.Warrior, "最强忍者");
            Add("小炮", HeroRole.Mage, "燃油炸弹");
            Add("游侠", HeroRole.Shooter, "齐射术");
            Add("冰法师", HeroRole.Controller, "冰爆冻结");
            Add("雅典娜", HeroRole.Support, "三重祝福");
        }

        public static IList<HeroDefinition> All
        {
            get { return Items; }
        }

        private static void Add(string name, HeroRole role, string skillName)
        {
            float damage;
            float interval;
            float range;
            float cooldown;
            string description;
            switch (role)
            {
                case HeroRole.Warrior:
                    damage = 27f;
                    interval = 0.85f;
                    range = 30f;
                    cooldown = 12f;
                    description = "对本路所有敌人造成 3.5 倍伤害。";
                    break;
                case HeroRole.Shooter:
                    damage = 20f;
                    interval = 0.48f;
                    range = 48f;
                    cooldown = 10f;
                    description = "锁定本路生命最高的敌人，造成 8 倍伤害。";
                    break;
                case HeroRole.Poison:
                    damage = 13f;
                    interval = 0.7f;
                    range = 40f;
                    cooldown = 15f;
                    description = "毒伤本路所有敌人，并在 6 秒内持续掉血。";
                    break;
                case HeroRole.Mage:
                    damage = 35f;
                    interval = 1.25f;
                    range = 44f;
                    cooldown = 16f;
                    description = "对本路所有敌人造成 5 倍范围伤害。";
                    break;
                case HeroRole.Summoner:
                    damage = 23f;
                    interval = 0.9f;
                    range = 32f;
                    cooldown = 14f;
                    description = "召唤物冲击本路敌人，造成 3 倍伤害并击退。 ";
                    break;
                case HeroRole.Controller:
                    damage = 15f;
                    interval = 0.8f;
                    range = 42f;
                    cooldown = 18f;
                    description = "造成 2 倍伤害，并冻结本路敌人 3 秒。";
                    break;
                default:
                    damage = 11f;
                    interval = 0.75f;
                    range = 52f;
                    cooldown = 20f;
                    description = "治疗基地 2 点生命，并让全场英雄攻速提升 6 秒。";
                    break;
            }
            Items.Add(new HeroDefinition(name, name, role, skillName, description,
                damage, interval, range, cooldown, Items.Count));
        }
    }

    public sealed class TowerDefenseModel
    {
        public const int LaneCount = 3;
        public const int SlotsPerLane = 3;
        public const int SlotCount = LaneCount * SlotsPerLane;
        public const int MaxStar = 4;
        public const float RoundDuration = 180f;
        public const int MaxBaseHealth = 30;
        private static readonly int[] SlotPositions = { 25, 50, 75 };

        private readonly List<HeroUnit> heroes = new List<HeroUnit>();
        private readonly List<EnemyUnit> enemies = new List<EnemyUnit>();
        private readonly List<HeroDefinition> battleHeroes = new List<HeroDefinition>();
        private System.Random random;
        private int nextHeroId;
        private int nextEnemyId;
        private float spawnTimer;
        private bool bossSpawned;

        public event Action<string> Message;
        public event Action Changed;
        public event Action<HeroUnit, EnemyUnit> AttackPerformed;
        public event Action<HeroUnit> SkillPerformed;
        public event Action<HeroUnit> HeroSummoned;
        public event Action<HeroUnit> HeroMerged;
        public event Action<int> EnemyLeaked;

        public BattleState State { get; private set; }
        public float Elapsed { get; private set; }
        public int Gold { get; private set; }
        public int BaseHealth { get; private set; }
        public int Kills { get; private set; }
        public int SummonCount { get; private set; }
        public int CurrentWave { get; private set; }
        public float SupportBuffTimer { get; private set; }
        public IList<HeroUnit> Heroes { get { return heroes; } }
        public IList<EnemyUnit> Enemies { get { return enemies; } }
        public IList<HeroDefinition> BattleHeroes { get { return battleHeroes; } }
        public int SummonCost { get { return Math.Min(100, 50 + SummonCount / 6 * 10); } }

        public TowerDefenseModel(int seed)
        {
            Reset(seed);
        }

        public void Reset(int seed)
        {
            random = new System.Random(seed);
            heroes.Clear();
            enemies.Clear();
            battleHeroes.Clear();
            var pool = new List<HeroDefinition>(HeroCatalog.All);
            for (var i = 0; i < 8 && pool.Count > 0; i++)
            {
                var index = random.Next(pool.Count);
                battleHeroes.Add(pool[index]);
                pool.RemoveAt(index);
            }
            nextHeroId = 1;
            nextEnemyId = 1;
            spawnTimer = 1f;
            bossSpawned = false;
            State = BattleState.Ready;
            Elapsed = 0f;
            Gold = 160;
            BaseHealth = MaxBaseHealth;
            Kills = 0;
            SummonCount = 0;
            CurrentWave = 1;
            SupportBuffTimer = 0f;
            NotifyChanged();
        }

        public void Start()
        {
            if (State != BattleState.Ready)
                return;
            State = BattleState.Running;
            Say("战斗开始：召唤英雄，守住三条路线。");
            NotifyChanged();
        }

        public HeroUnit HeroAt(int slot)
        {
            for (var i = 0; i < heroes.Count; i++)
            {
                if (heroes[i].Slot == slot)
                    return heroes[i];
            }
            return null;
        }

        public bool TrySummon(out HeroUnit summoned, out string error)
        {
            var slot = FirstEmptySlot();
            if (slot < 0)
            {
                summoned = null;
                error = "阵地已满，请先合成或出售英雄。";
                return false;
            }
            return TrySummonAt(slot, out summoned, out error);
        }

        public bool TrySummonAt(int slot, out HeroUnit summoned, out string error)
        {
            summoned = null;
            error = null;
            if (State != BattleState.Running)
            {
                error = "请先开始战斗。";
                return false;
            }
            if (slot < 0 || slot >= SlotCount || HeroAt(slot) != null)
            {
                error = "该位置无法召唤英雄。";
                return false;
            }
            var cost = SummonCost;
            if (Gold < cost)
            {
                error = "金币不足，召唤需要 " + cost + " 金币。";
                return false;
            }

            Gold -= cost;
            SummonCount++;
            var definition = battleHeroes[random.Next(battleHeroes.Count)];
            var trait = (HeroTrait)random.Next(1, 6);
            summoned = new HeroUnit(nextHeroId++, definition, 1, trait, slot);
            heroes.Add(summoned);
            Say("召唤 " + summoned.Definition.Name + "，天赋「" + TraitName(trait) + "」");
            var summonedHandler = HeroSummoned;
            if (summonedHandler != null)
                summonedHandler(summoned);
            NotifyChanged();
            return true;
        }

        public bool TryMoveOrMerge(int fromSlot, int toSlot, out string error)
        {
            error = null;
            if (State != BattleState.Running)
            {
                error = "战斗尚未开始。";
                return false;
            }
            if (fromSlot == toSlot || fromSlot < 0 || fromSlot >= SlotCount || toSlot < 0 || toSlot >= SlotCount)
            {
                error = "请选择有效的位置。";
                return false;
            }
            var source = HeroAt(fromSlot);
            if (source == null)
            {
                error = "起始位置没有英雄。";
                return false;
            }
            var target = HeroAt(toSlot);
            if (target == null)
            {
                source.Slot = toSlot;
                NotifyChanged();
                return true;
            }
            if (target.Definition.Id != source.Definition.Id || target.Star != source.Star)
            {
                error = "只有同名且同星级的英雄才能合成。";
                return false;
            }
            if (target.Star >= MaxStar)
            {
                error = "该英雄已达到最高星级。";
                return false;
            }

            target.Star++;
            target.SkillTimer = 0f;
            target.AttackTimer = 0f;
            heroes.Remove(source);
            Say(target.Definition.Name + " 合成至 " + target.Star + " 星，伤害大幅提升！");
            var mergedHandler = HeroMerged;
            if (mergedHandler != null)
                mergedHandler(target);
            NotifyChanged();
            return true;
        }

        public bool TryAutoMerge(out string error)
        {
            for (var i = 0; i < heroes.Count; i++)
            {
                for (var j = i + 1; j < heroes.Count; j++)
                {
                    if (heroes[i].Definition.Id == heroes[j].Definition.Id && heroes[i].Star == heroes[j].Star && heroes[i].Star < MaxStar)
                        return TryMoveOrMerge(heroes[j].Slot, heroes[i].Slot, out error);
                }
            }
            error = "没有可合成的同名同星英雄。";
            return false;
        }

        public bool TrySell(int slot, out string error)
        {
            error = null;
            var hero = HeroAt(slot);
            if (hero == null)
            {
                error = "该位置没有英雄。";
                return false;
            }
            Gold += hero.SellPrice;
            Say("出售 " + hero.Star + " 星 " + hero.Definition.Name + "，获得 " + hero.SellPrice + " 金币。");
            heroes.Remove(hero);
            NotifyChanged();
            return true;
        }

        public bool TryCastSkill(int slot, out string error)
        {
            error = null;
            var hero = HeroAt(slot);
            if (hero == null)
            {
                error = "请先选择一个英雄。";
                return false;
            }
            if (State != BattleState.Running)
            {
                error = "战斗尚未开始。";
                return false;
            }
            if (hero.SkillTimer > 0f)
            {
                error = hero.Definition.SkillName + " 冷却中，还需 " + Math.Ceiling(hero.SkillTimer) + " 秒。";
                return false;
            }

            var role = hero.Definition.Role;
            if (role != HeroRole.Support && !HasEnemyInLane(LaneOf(slot)))
            {
                error = "本路暂时没有目标。";
                return false;
            }

            hero.SkillTimer = hero.Cooldown;
            var lane = LaneOf(slot);
            switch (role)
            {
                case HeroRole.Warrior:
                    DamageLane(lane, hero.Damage * 3.5f);
                    break;
                case HeroRole.Shooter:
                    var strongest = StrongestInLane(lane);
                    if (strongest != null)
                        DamageEnemy(strongest, hero.Damage * 8f);
                    break;
                case HeroRole.Poison:
                    foreach (var enemy in EnemiesInLane(lane))
                    {
                        DamageEnemy(enemy, hero.Damage * 1.5f);
                        enemy.PoisonDps = Math.Max(enemy.PoisonDps, hero.Damage * 1.2f);
                        enemy.PoisonTimer = Math.Max(enemy.PoisonTimer, 6f);
                    }
                    break;
                case HeroRole.Mage:
                    DamageLane(lane, hero.Damage * 5f);
                    break;
                case HeroRole.Summoner:
                    foreach (var enemy in EnemiesInLane(lane))
                    {
                        DamageEnemy(enemy, hero.Damage * 3f);
                        enemy.Position = Math.Min(105f, enemy.Position + 12f);
                    }
                    break;
                case HeroRole.Controller:
                    foreach (var enemy in EnemiesInLane(lane))
                    {
                        DamageEnemy(enemy, hero.Damage * 2f);
                        enemy.FreezeTimer = Math.Max(enemy.FreezeTimer, 3f);
                    }
                    break;
                case HeroRole.Support:
                    BaseHealth = Math.Min(MaxBaseHealth, BaseHealth + 2);
                    SupportBuffTimer = 6f;
                    break;
            }
            Say(hero.Definition.Name + " 释放「" + hero.Definition.SkillName + "」！");
            var skillHandler = SkillPerformed;
            if (skillHandler != null)
                skillHandler(hero);
            RemoveDeadAndReward();
            NotifyChanged();
            return true;
        }

        public void Tick(float deltaTime)
        {
            if (State != BattleState.Running)
                return;
            if (deltaTime <= 0f)
                return;
            var dt = Math.Min(deltaTime, 0.5f);
            Elapsed += dt;
            CurrentWave = Math.Min(6, 1 + (int)(Elapsed / 30f));
            SupportBuffTimer = Math.Max(0f, SupportBuffTimer - dt);

            UpdateSpawns(dt);
            UpdateHeroes(dt);
            UpdateEnemies(dt);
            RemoveDeadAndReward();

            if (BaseHealth <= 0)
            {
                BaseHealth = 0;
                State = BattleState.Lost;
                Say("基地被攻破，本次守卫结束。");
            }
            else if (Elapsed >= RoundDuration)
            {
                Elapsed = RoundDuration;
                State = BattleState.Won;
                Say("成功守住 3 分钟，获得胜利！");
            }
            NotifyChanged();
        }

        public static int LaneOf(int slot)
        {
            return slot / SlotsPerLane;
        }

        public static int SlotPosition(int slot)
        {
            return SlotPositions[slot % SlotsPerLane];
        }

        public static string TraitName(HeroTrait trait)
        {
            switch (trait)
            {
                case HeroTrait.Power: return "强攻";
                case HeroTrait.Haste: return "急速";
                case HeroTrait.Scope: return "远射";
                case HeroTrait.Critical: return "暴击";
                case HeroTrait.Bounty: return "赏金";
                default: return "无";
            }
        }

        private void UpdateSpawns(float dt)
        {
            if (!bossSpawned && Elapsed >= 150f)
            {
                bossSpawned = true;
                SpawnEnemy(EnemyKind.Boss, random.Next(LaneCount));
                Say("警告：深渊领主进入战场！");
            }

            spawnTimer -= dt;
            if (spawnTimer > 0f)
                return;
            spawnTimer += Math.Max(0.85f, 2.1f - Elapsed * 0.0065f);
            var roll = random.Next(100);
            var kind = EnemyKind.Grunt;
            if (CurrentWave >= 2 && roll < 24)
                kind = EnemyKind.Runner;
            if (CurrentWave >= 3 && roll >= 76)
                kind = EnemyKind.Tank;
            SpawnEnemy(kind, random.Next(LaneCount));
        }

        private void SpawnEnemy(EnemyKind kind, int lane)
        {
            var scale = 1f + Elapsed / 95f;
            float hp;
            float speed;
            int damage;
            int reward;
            switch (kind)
            {
                case EnemyKind.Runner:
                    hp = 29f * scale;
                    speed = 8.4f;
                    damage = 1;
                    reward = 10;
                    break;
                case EnemyKind.Tank:
                    hp = 145f * scale;
                    speed = 3f;
                    damage = 2;
                    reward = 18;
                    break;
                case EnemyKind.Boss:
                    hp = 1500f * (1f + Elapsed / 180f);
                    speed = 2.1f;
                    damage = 5;
                    reward = 150;
                    break;
                default:
                    hp = 42f * scale;
                    speed = 4.8f;
                    damage = 1;
                    reward = 9;
                    break;
            }
            enemies.Add(new EnemyUnit(nextEnemyId++, kind, lane, hp, speed, damage, reward));
        }

        private void UpdateHeroes(float dt)
        {
            foreach (var hero in heroes)
            {
                hero.SkillTimer = Math.Max(0f, hero.SkillTimer - dt);
                hero.BuffTimer = Math.Max(0f, hero.BuffTimer - dt);
                var haste = SupportBuffTimer > 0f || hero.BuffTimer > 0f ? 1.6f : 1f;
                hero.AttackTimer -= dt * haste;
                if (hero.AttackTimer > 0f)
                    continue;

                var target = FindTarget(hero);
                if (target == null)
                {
                    hero.AttackTimer = 0f;
                    continue;
                }

                Attack(hero, target);
                hero.AttackTimer = hero.AttackInterval;
            }
        }

        private EnemyUnit FindTarget(HeroUnit hero)
        {
            EnemyUnit best = null;
            var lane = LaneOf(hero.Slot);
            var position = SlotPosition(hero.Slot);
            foreach (var enemy in enemies)
            {
                if (enemy.Lane != lane || enemy.Hp <= 0f)
                    continue;
                if (Math.Abs(enemy.Position - position) > hero.Range)
                    continue;
                if (best == null || enemy.Position < best.Position)
                    best = enemy;
            }
            return best;
        }

        private void Attack(HeroUnit hero, EnemyUnit target)
        {
            var critical = random.NextDouble() < hero.CritChance;
            var damage = hero.Damage * (critical ? 2f : 1f);
            DamageEnemy(target, damage);

            if (hero.Definition.Role == HeroRole.Mage)
            {
                foreach (var enemy in enemies)
                {
                    if (enemy != target && enemy.Lane == target.Lane && enemy.Hp > 0f && Math.Abs(enemy.Position - target.Position) <= 7f)
                        DamageEnemy(enemy, damage * 0.45f);
                }
            }
            else if (hero.Definition.Role == HeroRole.Poison)
            {
                target.PoisonDps = Math.Max(target.PoisonDps, hero.Damage * 0.4f);
                target.PoisonTimer = Math.Max(target.PoisonTimer, 3f);
            }
            else if (hero.Definition.Role == HeroRole.Controller)
            {
                target.SlowTimer = Math.Max(target.SlowTimer, 1f);
            }

            var attackHandler = AttackPerformed;
            if (attackHandler != null)
                attackHandler(hero, target);
        }

        private void UpdateEnemies(float dt)
        {
            for (var i = enemies.Count - 1; i >= 0; i--)
            {
                var enemy = enemies[i];
                if (enemy.Hp <= 0f)
                    continue;

                if (enemy.PoisonTimer > 0f)
                {
                    enemy.PoisonTimer -= dt;
                    enemy.Hp -= enemy.PoisonDps * dt;
                }

                if (enemy.Hp <= 0f)
                    continue;

                if (enemy.FreezeTimer > 0f)
                {
                    enemy.FreezeTimer -= dt;
                    continue;
                }

                enemy.SlowTimer = Math.Max(0f, enemy.SlowTimer - dt);
                var slow = enemy.SlowTimer > 0f ? 0.55f : 1f;
                enemy.Position -= enemy.Speed * slow * dt;
                if (enemy.Position > 0f)
                    continue;

                BaseHealth -= enemy.BaseDamage;
                Say((enemy.Kind == EnemyKind.Boss ? "深渊领主" : "敌人") + " 突破防线，基地 -" + enemy.BaseDamage + "。");
                enemies.RemoveAt(i);
                var leakedHandler = EnemyLeaked;
                if (leakedHandler != null)
                    leakedHandler(enemy.Lane);
                if (BaseHealth <= 0)
                    break;
            }
        }

        private void RemoveDeadAndReward()
        {
            for (var i = enemies.Count - 1; i >= 0; i--)
            {
                var enemy = enemies[i];
                if (enemy.Hp > 0f)
                    continue;
                var bountyScale = HasTrait(HeroTrait.Bounty) ? 1.25f : 1f;
                Gold += (int)Math.Round(enemy.Reward * bountyScale);
                Kills++;
                if (enemy.Kind == EnemyKind.Boss)
                    Say("深渊领主被击败，奖励 " + enemy.Reward + " 金币！");
                enemies.RemoveAt(i);
            }
        }

        private bool HasTrait(HeroTrait trait)
        {
            foreach (var hero in heroes)
            {
                if (hero.Trait == trait)
                    return true;
            }
            return false;
        }

        private void DamageLane(int lane, float damage)
        {
            foreach (var enemy in EnemiesInLane(lane))
                DamageEnemy(enemy, damage);
        }

        private void DamageEnemy(EnemyUnit enemy, float damage)
        {
            if (enemy.Hp > 0f)
                enemy.Hp -= Math.Max(1f, damage);
        }

        private List<EnemyUnit> EnemiesInLane(int lane)
        {
            var result = new List<EnemyUnit>();
            foreach (var enemy in enemies)
            {
                if (enemy.Lane == lane && enemy.Hp > 0f)
                    result.Add(enemy);
            }
            return result;
        }

        private EnemyUnit StrongestInLane(int lane)
        {
            EnemyUnit result = null;
            foreach (var enemy in enemies)
            {
                if (enemy.Lane == lane && enemy.Hp > 0f && (result == null || enemy.Hp > result.Hp))
                    result = enemy;
            }
            return result;
        }

        private bool HasEnemyInLane(int lane)
        {
            foreach (var enemy in enemies)
            {
                if (enemy.Lane == lane && enemy.Hp > 0f)
                    return true;
            }
            return false;
        }

        private int FirstEmptySlot()
        {
            for (var slot = 0; slot < SlotCount; slot++)
            {
                if (HeroAt(slot) == null)
                    return slot;
            }
            return -1;
        }

        private void Say(string message)
        {
            var handler = Message;
            if (handler != null)
                handler(message);
        }

        private void NotifyChanged()
        {
            var handler = Changed;
            if (handler != null)
                handler();
        }
    }
}
