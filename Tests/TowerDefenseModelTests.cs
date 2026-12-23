using System;
using ComboDemo.TowerDefense;

internal static class TowerDefenseModelTests
{
    private static int assertions;

    private static void Check(bool condition, string message)
    {
        assertions++;
        if (!condition)
            throw new Exception(message);
    }

    private static TowerDefenseModel Started(int seed = 7)
    {
        var model = new TowerDefenseModel(seed);
        model.Start();
        return model;
    }

    private static HeroDefinition Definition(string name, HeroRole role)
    {
        return new HeroDefinition(name, name, role, "测试技能", "测试效果", 100f, 1f, 50f, 12f);
    }

    private static HeroUnit AddHero(TowerDefenseModel model, int slot, string name, HeroRole role, int star = 1, HeroTrait trait = HeroTrait.None)
    {
        var hero = new HeroUnit(1000 + slot, Definition(name, role), star, trait, slot);
        model.Heroes.Add(hero);
        return hero;
    }

    private static EnemyUnit AddEnemy(TowerDefenseModel model, int lane, float hp = 1000f, float position = 25f, EnemyKind kind = EnemyKind.Grunt, float speed = 0f)
    {
        var enemy = new EnemyUnit(2000 + model.Enemies.Count, kind, lane, hp, speed, 1, 10) { Position = position };
        model.Enemies.Add(enemy);
        return enemy;
    }

    private static void TestStart()
    {
        var model = new TowerDefenseModel(1);
        Check(model.State == BattleState.Ready, "New battle must be ready");
        Check(model.Gold == 160 && model.BaseHealth == 30, "Initial resources changed");
        model.Start();
        Check(model.State == BattleState.Running, "Start did not enter running state");
    }

    private static void TestDeterministicSummon()
    {
        var first = Started();
        var second = Started();
        HeroUnit a, b;
        string error;
        Check(first.BattleHeroes.Count == 8 && second.BattleHeroes.Count == 8, "Each battle must use an eight-hero pool");
        Check(first.BattleHeroes[0].Id == second.BattleHeroes[0].Id, "Same seed must produce the same hero pool");
        Check(first.TrySummon(out a, out error), error);
        Check(second.TrySummon(out b, out error), error);
        Check(a.Definition.Id == b.Definition.Id && a.Trait == b.Trait, "Same seed must produce same summon");
        Check(a.Slot == 0 && first.Gold == 110 && first.SummonCount == 1, "Summon cost or slot is wrong");
        Check(first.SummonCost == 50, "Early summon cost must stay at 50");
        for (var i = 0; i < HeroCatalog.All.Count; i++)
            Check(HeroCatalog.All[i].ArtIndex == i, "Hero art index must match the website order");
    }

    private static void TestSummonAt()
    {
        var model = Started();
        HeroUnit hero;
        string error;
        Check(model.TrySummonAt(4, out hero, out error), error);
        Check(hero.Slot == 4 && model.HeroAt(4) == hero, "Targeted summon must use the chosen platform");
        Check(!model.TrySummonAt(4, out hero, out error), "Occupied platform must reject a summon");
    }

    private static void TestMergeRules()
    {
        var model = Started();
        var target = AddHero(model, 0, "测试英雄", HeroRole.Warrior);
        AddHero(model, 1, "测试英雄", HeroRole.Warrior);
        AddHero(model, 2, "其他英雄", HeroRole.Warrior);
        string error;
        Check(!model.TryMoveOrMerge(0, 2, out error), "Different heroes must not merge");
        Check(model.TryMoveOrMerge(1, 0, out error), error);
        Check(target.Star == 2, "Same hero and star must merge upward");
        Check(model.HeroAt(1) == null && model.Heroes.Count == 2, "Merge must consume source hero");
        Check(Math.Abs(model.HeroAt(0).Damage - 190f) < 0.01f, "Star scaling must increase damage");
    }

    private static void TestMergeConsumesOnlyMatchingStar()
    {
        var model = Started();
        var target = AddHero(model, 0, "测试英雄", HeroRole.Mage, 2);
        AddHero(model, 1, "测试英雄", HeroRole.Mage, 1);
        string error;
        Check(!model.TryMoveOrMerge(1, 0, out error), "Different star levels must not merge");
        Check(target.Star == 2 && model.Heroes.Count == 2, "Failed merge changed the board");
        model.Heroes[1].Star = 4;
        target.Star = 4;
        Check(!model.TryMoveOrMerge(1, 0, out error), "Max-star hero must not merge");
    }

    private static void TestSkillsAndCooldown()
    {
        var model = Started();
        var warrior = AddHero(model, 0, "战士", HeroRole.Warrior);
        var enemy = AddEnemy(model, 0);
        string error;
        Check(model.TryCastSkill(0, out error), error);
        Check(enemy.Hp == 650f, "Warrior skill must deal 3.5x damage to its lane");
        Check(warrior.SkillTimer == warrior.Cooldown, "Skill must enter cooldown");
        Check(!model.TryCastSkill(0, out error) && error.Contains("冷却"), "Cooldown was not enforced");

        var controller = AddHero(model, 3, "控制", HeroRole.Controller);
        var frozen = AddEnemy(model, 1);
        Check(model.TryCastSkill(3, out error), error);
        Check(frozen.Hp == 800f && frozen.FreezeTimer == 3f, "Controller skill must damage and freeze");
        Check(controller.SkillTimer > 0f, "Controller skill did not start cooldown");
    }

    private static void TestSupportAndBounty()
    {
        var model = Started();
        AddHero(model, 0, "辅助", HeroRole.Support);
        string error;
        Check(model.TryCastSkill(0, out error), error);
        Check(model.SupportBuffTimer == 6f, "Support buff was not applied");
        Check(model.BaseHealth == TowerDefenseModel.MaxBaseHealth, "Healing must not exceed max health");

        model = Started();
        AddHero(model, 0, "赏金", HeroRole.Warrior, 1, HeroTrait.Bounty);
        AddEnemy(model, 0, 10f);
        var gold = model.Gold;
        Check(model.TryCastSkill(0, out error), error);
        Check(model.Gold == gold + 12, "Bounty trait must round the 25% bonus");
    }

    private static void TestEnemyLeakAndFreeze()
    {
        var model = Started();
        AddEnemy(model, 2, 100f, 1f, EnemyKind.Grunt, 10f);
        model.Tick(0.2f);
        Check(model.BaseHealth == 29, "Enemy reaching the base must deal damage");
        Check(model.Enemies.Count == 0, "Leaked enemy must leave the field");

        var frozen = AddEnemy(model, 1, 100f, 50f, EnemyKind.Grunt, 10f);
        frozen.FreezeTimer = 1f;
        model.Tick(0.5f);
        Check(frozen.Position == 50f, "Frozen enemy must not move");

        model = Started();
        var poisoned = AddEnemy(model, 0, 5f, 1f, EnemyKind.Grunt, 20f);
        poisoned.PoisonTimer = 1f;
        poisoned.PoisonDps = 20f;
        model.Tick(0.5f);
        Check(model.Enemies.Count == 0 && model.BaseHealth == TowerDefenseModel.MaxBaseHealth,
            "An enemy killed by poison must not also leak through the base");
    }

    private static void TestSellingAndVictory()
    {
        var model = Started();
        AddHero(model, 0, "出售", HeroRole.Shooter, 3);
        string error;
        Check(model.TrySell(0, out error), error);
        Check(model.Gold == 220 && model.Heroes.Count == 0, "Sell price or removal is wrong");

        model = Started();
        for (var slot = 0; slot < TowerDefenseModel.SlotCount; slot++)
            AddHero(model, slot, "守卫" + slot, HeroRole.Mage, 4);
        for (var i = 0; i < 360; i++)
            model.Tick(0.5f);
        Check(model.State == BattleState.Won, "Strong defense must win after 180 seconds");
        Check(model.Elapsed == TowerDefenseModel.RoundDuration, "Victory must cap elapsed time at round duration");
    }

    public static void Main()
    {
        TestStart();
        TestDeterministicSummon();
        TestSummonAt();
        TestMergeRules();
        TestMergeConsumesOnlyMatchingStar();
        TestSkillsAndCooldown();
        TestSupportAndBounty();
        TestEnemyLeakAndFreeze();
        TestSellingAndVictory();
        Console.WriteLine("TowerDefenseModel: " + assertions + " assertions passed");
    }
}
