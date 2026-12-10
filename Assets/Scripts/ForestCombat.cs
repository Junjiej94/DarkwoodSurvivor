using UnityEngine;
using Random = UnityEngine.Random;

public partial class ForestGame
{
    class Enemy
    {
        public Vector2 point;
        public int kind, hp, maxHp, attacks;
        public bool alerted;
        public float ready, barrierEnd, pathReady, attackEnd, walkPhase;
        public int attackFacing, walkFacing;
        public bool walking;
        public Vector2Int goal;
        public System.Collections.Generic.List<Vector2Int> path;
        public SpriteRenderer art;
        public ForestAnimatedActor animation;
        public float Size => kind < 2 ? 1 : kind;
    }

    class Shot
    {
        public Vector2 direction;
        public float remaining;
        public int damage;
        public bool friendly, destroysTrees;
        public SpriteRenderer art;
    }

    Sprite bowArrow, staffMagicOrb, enemyForestEnergyBall, caveSpiderWebBall, caveBossEnergyBall;

    Enemy NewEnemy(Vector2Int cell, int kind)
    {
        int health = (kind == 3 ? 120 : kind == 2 ? 42 : kind == 1 ? 10 : 12)
            + (room - 1) * (kind + 1) * 4;
        return new Enemy { point = Point(cell), kind = kind, hp = health, maxHp = health };
    }

    void WakeEnemies()
    {
        var cell = Cell(position);
        if (lastWakeCell == cell) return;
        lastWakeCell = cell;
        float reach = Mathf.Max(22, aggro + 1, fireballRange + 1);
        foreach (Weapon weapon in weapons) reach = Mathf.Max(reach, weapon.range + 1, weapon.bulletRange + 1);
        int radius = Mathf.Min(Columns, Mathf.CeilToInt(reach));
        for (int y = Mathf.Max(0, cell.y - radius); y <= Mathf.Min(Rows - 1, cell.y + radius); y++)
        for (int x = Mathf.Max(0, cell.x - radius); x <= Mathf.Min(Columns - 1, cell.x + radius); x++)
        {
            var key = new Vector2Int(x, y);
            if (!dormant.TryGetValue(key, out Enemy enemy)) continue;
            dormant.Remove(key);
            Sprite art = EnemyArt(enemy.kind);
            Color tint = enemy.kind == 3 ? new Color(.7f, .1f, .24f) : enemy.kind == 2 ? new Color(.83f, .3f, .12f) :
                enemy.kind == 1 ? new Color(.68f, .32f, .76f) : new Color(.8f, .22f, .28f);
            // Cave prefabs reuse forest Animator controllers. Render cave enemies directly,
            // so their generated cave walk-sheet is the only system that writes the sprite.
            ForestAnimatedActor prefab = InCave ? null : EnemyPrefab(enemy.kind);
            enemy.animation = SpawnActor(prefab, enemy.point, enemy.Size, 2);
            enemy.art = enemy.animation ? enemy.animation.mainSprite : DrawSprite("Enemy", art, tint, enemy.point, enemy.Size, 2);
            enemies.Add(enemy);
        }
    }

    void TickEnemies(float dt)
    {
        WakeEnemies();
        foreach (Enemy enemy in enemies)
        {
            enemy.walking = false;
            Vector2 delta = position - enemy.point;
            float distance = delta.magnitude;
            bool sanctuary = safe.Contains(Cell(position));
            enemy.alerted = !sanctuary && distance <= (enemy.alerted ? Mathf.Max(aggro, dropAggro) : aggro);
            if (enemy.kind == 3)
                enemy.art.color = time < enemy.barrierEnd ? new Color(.3f, .75f, 1) :
                    EnemyArt(3) ? Color.white : new Color(.7f, .1f, .24f);
            if (!enemy.alerted || dead) continue;
            float reach = enemy.kind == 0 ? 1.05f : enemy.kind == 1 ? 6 : enemy.kind + .3f;
            if (distance > reach)
            {
                Vector2 previous = enemy.point;
                Vector2 next = FollowPath(enemy, reach, dt);
                if (!safe.Contains(Cell(next))) enemy.point = next;
                Vector2 moved = enemy.point - previous;
                if (moved.sqrMagnitude > .000001f)
                {
                    enemy.walking = true;
                    enemy.walkFacing = EnemyAttackFacing(moved);
                    enemy.walkPhase += dt * EnemyWalkFramesPerSecond;
                }
                if (enemy.animation) enemy.animation.transform.position = enemy.point;
                else enemy.art.transform.position = enemy.point;
            }
            if (time < enemy.ready) continue;
            if (enemy.kind < 2 && distance > reach) continue;
            if (enemy.kind >= 2 && distance > 8) continue;
            enemy.ready = time + (enemy.kind >= 2 ? 1.6f : 1.1f);
            enemy.attacks++;
            if (enemy.animation)
            {
                // Match the attack pose to the direction used by the projectile.
                enemy.animation.Face(delta);
                enemy.animation.Trigger("Attack");
            }
            else StartEnemyAttack(enemy, delta);
            if (enemy.kind >= 2) SmashTrees(enemy.point, enemy.Size / 2 + 1);
            int damage = enemy.kind + room + 1;
            if (enemy.kind == 3 && enemy.attacks % 4 == 0)
            {
                enemy.barrierEnd = time + 1.4f;
                for (int i = 0; i < 8; i++)
                    EnemyShot(enemy, Quaternion.Euler(0, 0, 45 * i) * delta.normalized, damage);
            }
            else if (enemy.kind == 0 || (enemy.kind >= 2 && distance <= reach && enemy.attacks % 2 == 1))
                Hurt(damage);
            else if (enemy.kind >= 2 && enemy.attacks % 2 == 0)
            {
                for (int i = -1; i <= 1; i++)
                    EnemyShot(enemy, Quaternion.Euler(0, 0, i * 22) * delta.normalized, damage);
            }
            else EnemyShot(enemy, delta.normalized, damage);
        }
    }

    void EnemyShot(Enemy enemy, Vector2 direction, int damage)
    {
        Sprite projectile = null;
        float projectileSize = .18f;
        bool rotateWithDirection = false;
        Color color = InCave ? new Color(.6f, .8f, .85f) : new Color(1, .2f, .48f);

        if (InCave && enemy.kind == 1)
        {
            projectile = ProjectileSprite("Projectiles/cave_spider_web_ball", ref caveSpiderWebBall);
            projectileSize = .5f;
            color = Color.white;
        }
        else if (InCave && enemy.kind == 3)
        {
            projectile = ProjectileSprite("Projectiles/cave_boss_energy_ball", ref caveBossEnergyBall);
            projectileSize = .65f;
            color = Color.white;
        }
        else if (!InCave && enemy.kind == 1)
        {
            // The mushroom archer fires the same directional arrow as the player bow.
            PlaySfx(enemyShootSfx);
            projectile = ProjectileSprite("Projectiles/bow_arrow", ref bowArrow);
            projectileSize = .8f;
            rotateWithDirection = true;
            color = Color.white;
        }
        else if (!InCave && enemy.kind >= 2)
        {
            projectile = ProjectileSprite("Projectiles/enemy_forest_energy_ball", ref enemyForestEnergyBall);
            projectileSize = .48f;
            color = Color.white;
        }

        SpawnShot(enemy.point, direction, damage, 12, false, color, enemy.kind >= 2,
            projectile, projectileSize, rotateWithDirection);
    }

    Enemy Aim(float range, bool priority)
    {
        Enemy closest = null;
        float best = range * range;
        foreach (Enemy enemy in enemies)
        {
            float distance = Vector2.SqrMagnitude(enemy.point - position);
            if (distance > range * range) continue;
            bool elite = enemy.kind >= 2;
            bool currentElite = closest != null && closest.kind >= 2;
            if (priority && currentElite && !elite) continue;
            if (distance > best && (!priority || !elite || currentElite)) continue;
            best = distance;
            closest = enemy;
        }
        return closest;
    }

    Sprite ProjectileSprite(string path, ref Sprite cache)
    {
        if (cache) return cache;
        Texture2D texture = Resources.Load<Texture2D>(path);
        if (!texture)
        {
            Debug.LogWarning("Projectile sprite is missing: " + path, this);
            return null;
        }
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        cache = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
            Vector2.one * .5f, texture.width);
        return cache;
    }

    void SpawnShot(Vector2 origin, Vector2 direction, int damage, float range, bool friendly, Color color,
        bool destroysTrees = false, Sprite projectileSprite = null, float projectileSize = .18f,
        bool rotateWithDirection = false, bool visible = true)
    {
        if (direction == Vector2.zero) direction = Vector2.right;
        float size = projectileSprite ? projectileSize : damage == fireballDamage ? .35f : .18f;
        SpriteRenderer art = DrawSprite("Projectile", projectileSprite, color, origin, size, 4);
        art.enabled = visible;
        if (rotateWithDirection) art.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        shots.Add(new Shot { direction = direction, remaining = range, damage = damage, friendly = friendly,
            destroysTrees = destroysTrees, art = art });
    }

    void TickShots(float dt)
    {
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            Shot shot = shots[i];
            float distance = Mathf.Min(shot.remaining, dt * (shot.friendly ? 20 : 8));
            int steps = Mathf.Max(1, Mathf.CeilToInt(distance / .15f));
            Vector2 delta = shot.direction * (distance / steps);
            Vector2 point = shot.art.transform.position;
            bool hit = false;
            for (int j = 0; j < steps && !hit; j++)
            {
                point += delta;
                if (shot.destroysTrees) DestroyTree(Cell(point));
                hit = Blocked(point, 0);
                if (hit || shot.damage == 0) continue;
                if (!shot.friendly)
                {
                    hit = safe.Contains(Cell(point)) || Vector2.SqrMagnitude(position - point) < .16f;
                    if (hit && !safe.Contains(Cell(point))) Hurt(shot.damage);
                    continue;
                }
                for (int k = 0; k < enemies.Count; k++)
                {
                    Enemy enemy = enemies[k];
                    Vector2 offset = point - enemy.point;
                    if (Mathf.Abs(offset.x) > enemy.Size / 2 || Mathf.Abs(offset.y) > enemy.Size / 2) continue;
                    DamageEnemy(enemy, shot.damage);
                    hit = true;
                    break;
                }
            }
            shot.art.transform.position = point;
            shot.remaining -= distance;
            if (!hit && shot.remaining > 0) continue;
            Destroy(shot.art.gameObject);
            shots.RemoveAt(i);
        }
    }

    void DamageEnemy(Enemy enemy, int damage)
    {
        if (time < enemy.barrierEnd) return;
        enemy.hp -= damage;
        if (enemy.animation) enemy.animation.Trigger("Hurt");
        if (enemy.hp > 0) return;
        enemies.Remove(enemy);
        if (enemy.animation) enemy.animation.Die(true);
        else Destroy(enemy.art.gameObject);
        AddDrop("xp", enemy.point, enemy.kind == 3 ? 250 : enemy.kind == 2 ? 60 : 16);
        AddDrop("gold", enemy.point + Vector2.right * .23f, (enemy.kind + 1) * 3);
        if (Random.value < .55f) AddDrop("mana", enemy.point + Vector2.up * .25f, 1);
        if (Random.value < .25f) AddDrop("heart", enemy.point + Vector2.left * .25f, 1);
        if (enemy != boss) return;
        BeginBossEpilogue();
    }
}
