using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Battleground3D;

public enum GameScreenState
{
    MainMenu,
    Playing,
    Paused,
    MissionComplete
}

public class SupplyDrop
{
    public Vector3 Position;
    public bool IsMedkit;
    public float SpinAngle;
    public float LifeTime = 35f;
}

public class Game1 : Game
{
    private GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;

    private Terrain terrain;
    private Camera camera;
    private Texture2D heightMap;
    private SoundManager sound;

    private Model buildingModel;
    private Model humanModel;
    private Model gunModel;
    private bool hasHumanModel = false;
    private bool hasGunModel = false;

    private float humanScale = 0.037f;
    private float humanYOffset = 0f;
    private float gunWorldScale = 1.0f;
    private float gunFirstPersonScale = 1.0f;

    private List<Vector3> buildingPositions;
    private List<WorldCollider> worldObstacles;
    private List<Enemy> enemies;
    private List<Bullet> bullets;
    private List<SupplyDrop> supplyDrops;

    private MouseState prevMouse;
    private KeyboardState prevKeyboard;

    private Vector3 prevPlayerFeet;
    private float playerWalkTimer = 0f;
    private float playerLegSwing = 0f;

    private GameScreenState screenState = GameScreenState.MainMenu;
    private Rectangle deployButtonRect;
    private Rectangle povButtonRect;
    private Rectangle audioButtonRect;
    private Rectangle quitButtonRect;
    private Rectangle nextMissionButtonRect;

    public int PlayerHealth = 100;
    private const int MagCapacity = 30;
    private int currentMag = 30;
    private int reserveAmmo = 120;
    private bool isReloading = false;
    private float reloadTimer = 0f;
    private const float ReloadDuration = 1.25f;

    private float hitMarkerTimer = 0f;
    private bool hitMarkerKill = false;
    private float damageFlashTimer = 0f;
    private float muzzleFlashTimer = 0f;
    private string statusBannerText = "";
    private float statusBannerTimer = 0f;

    private int missionNumber = 1;
    private int totalMissionEnemies = 6;
    private int enemiesKilled = 0;
    private int totalScore = 0;
    private float missionTimer = 0f;

    private Texture2D pixelTexture;
    private BasicEffect laserEffect;
    private Random rng = new Random();

    private static readonly Dictionary<char, string[]> Font5x7 = new()
    {
        ['A'] = new[] { ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" },
        ['B'] = new[] { "####.", "#...#", "#...#", "####.", "#...#", "#...#", "####." },
        ['C'] = new[] { ".###.", "#...#", "#....", "#....", "#....", "#...#", ".###." },
        ['D'] = new[] { "####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####." },
        ['E'] = new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#####" },
        ['F'] = new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#...." },
        ['G'] = new[] { ".###.", "#...#", "#....", "#.###", "#...#", "#...#", ".###." },
        ['H'] = new[] { "#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" },
        ['I'] = new[] { ".###.", "..#..", "..#..", "..#..", "..#..", "..#..", ".###." },
        ['J'] = new[] { "..###", "...#.", "...#.", "...#.", "#..#.", "#..#.", ".##.." },
        ['K'] = new[] { "#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#" },
        ['L'] = new[] { "#....", "#....", "#....", "#....", "#....", "#....", "#####" },
        ['M'] = new[] { "#...#", "##.##", "#.#.#", "#...#", "#...#", "#...#", "#...#" },
        ['N'] = new[] { "#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#", "#...#" },
        ['O'] = new[] { ".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." },
        ['P'] = new[] { "####.", "#...#", "#...#", "####.", "#....", "#....", "#...." },
        ['Q'] = new[] { ".###.", "#...#", "#...#", "#...#", "#.#.#", "#..#.", ".##.#" },
        ['R'] = new[] { "####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#" },
        ['S'] = new[] { ".###.", "#...#", "#....", ".###.", "....#", "#...#", ".###." },
        ['T'] = new[] { "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.." },
        ['U'] = new[] { "#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." },
        ['V'] = new[] { "#...#", "#...#", "#...#", "#...#", ".#.#.", ".#.#.", "..#.." },
        ['W'] = new[] { "#...#", "#...#", "#...#", "#...#", "#.#.#", "##.##", "#...#" },
        ['X'] = new[] { "#...#", ".#.#.", "..#..", "..#..", "..#..", ".#.#.", "#...#" },
        ['Y'] = new[] { "#...#", ".#.#.", "..#..", "..#..", "..#..", "..#..", "..#.." },
        ['Z'] = new[] { "#####", "....#", "...#.", "..#..", ".#...", "#....", "#####" },
        ['0'] = new[] { ".###.", "#..##", "#.#.#", "##..#", "#...#", "#...#", ".###." },
        ['1'] = new[] { "..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".###." },
        ['2'] = new[] { ".###.", "#...#", "....#", "..##.", ".#...", "#....", "#####" },
        ['3'] = new[] { "####.", "....#", "....#", ".###.", "....#", "....#", "####." },
        ['4'] = new[] { "#...#", "#...#", "#...#", "#####", "....#", "....#", "....#" },
        ['5'] = new[] { "#####", "#....", "####.", "....#", "....#", "#...#", ".###." },
        ['6'] = new[] { ".###.", "#....", "#....", "####.", "#...#", "#...#", ".###." },
        ['7'] = new[] { "#####", "....#", "...#.", "..#..", ".#...", ".#...", ".#..." },
        ['8'] = new[] { ".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###." },
        ['9'] = new[] { ".###.", "#...#", "#...#", ".####", "....#", "....#", ".###." },
        [':'] = new[] { ".....", "..#..", "..#..", ".....", "..#..", "..#..", "....." },
        ['/'] = new[] { "....#", "...#.", "...#.", "..#..", ".#...", ".#...", "#...." },
        ['.'] = new[] { ".....", ".....", ".....", ".....", ".....", "..#..", "..#.." },
        ['-'] = new[] { ".....", ".....", ".....", ".###.", ".....", ".....", "....." },
        ['+'] = new[] { ".....", "..#..", "..#..", "#####", "..#..", "..#..", "....." },
        ['|'] = new[] { "..#..", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.." },
        ['['] = new[] { ".###.", ".#...", ".#...", ".#...", ".#...", ".#...", ".###." },
        [']'] = new[] { ".###.", "...#.", "...#.", "...#.", "...#.", "...#.", ".###." },
        ['('] = new[] { "...#.", "..#..", ".#...", ".#...", ".#...", "..#..", "...#." },
        [')'] = new[] { ".#...", "..#..", "...#.", "...#.", "...#.", "..#..", ".#..." },
        ['!'] = new[] { "..#..", "..#..", "..#..", "..#..", "..#..", ".....", "..#.." },
        [' '] = new[] { ".....", ".....", ".....", ".....", ".....", ".....", "....." }
    };

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
    }

    protected override void Initialize()
    {
        terrain = new Terrain();
        camera = new Camera(GraphicsDevice, terrain);
        sound = new SoundManager();
        prevPlayerFeet = camera.PlayerPosition;
        base.Initialize();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        heightMap = Content.Load<Texture2D>("heightmap");
        terrain.LoadHeightmap(GraphicsDevice, heightMap, 80f, 4f);

        buildingModel = Content.Load<Model>("building");

        LoadCustomModels();
        if (hasHumanModel) CalibrateHumanScale();
        if (hasGunModel) CalibrateGunScale();

        BuildRefinedMap();

        enemies = new List<Enemy>();
        bullets = new List<Bullet>();
        supplyDrops = new List<SupplyDrop>();

        pixelTexture = new Texture2D(GraphicsDevice, 1, 1);
        pixelTexture.SetData(new[] { Color.White });

        laserEffect = new BasicEffect(GraphicsDevice)
        {
            VertexColorEnabled = true
        };

        screenState = GameScreenState.MainMenu;
        camera.UpdateMenuOrbit(new GameTime());
    }

    private BoundingBox GetExactLocalModelBounds(Model model, float scale)
    {
        Matrix[] bones = new Matrix[model.Bones.Count];
        model.CopyAbsoluteBoneTransformsTo(bones);

        Vector3 min = new Vector3(float.MaxValue);
        Vector3 max = new Vector3(float.MinValue);
        bool foundVertices = false;

        foreach (ModelMesh mesh in model.Meshes)
        {
            Matrix world = bones[mesh.ParentBone.Index] * Matrix.CreateScale(scale);

            foreach (ModelMeshPart part in mesh.MeshParts)
            {
                try
                {
                    VertexDeclaration decl = part.VertexBuffer.VertexDeclaration;
                    int stride = decl.VertexStride;
                    int posOffset = -1;

                    foreach (VertexElement el in decl.GetVertexElements())
                    {
                        if (el.VertexElementUsage == VertexElementUsage.Position && el.VertexElementFormat == VertexElementFormat.Vector3)
                        {
                            posOffset = el.Offset;
                            break;
                        }
                    }

                    if (posOffset >= 0 && part.NumVertices > 0)
                    {
                        byte[] raw = new byte[part.NumVertices * stride];
                        part.VertexBuffer.GetData(part.VertexOffset * stride, raw, 0, raw.Length, 1);

                        for (int v = 0; v < part.NumVertices; v++)
                        {
                            int baseIdx = v * stride + posOffset;
                            float x = BitConverter.ToSingle(raw, baseIdx);
                            float y = BitConverter.ToSingle(raw, baseIdx + 4);
                            float z = BitConverter.ToSingle(raw, baseIdx + 8);

                            Vector3 transformed = Vector3.Transform(new Vector3(x, y, z), world);
                            min = Vector3.Min(min, transformed);
                            max = Vector3.Max(max, transformed);
                            foundVertices = true;
                        }
                    }
                }
                catch { }
            }
        }

        if (!foundVertices)
        {
            foreach (ModelMesh mesh in model.Meshes)
            {
                BoundingSphere s = mesh.BoundingSphere.Transform(bones[mesh.ParentBone.Index] * Matrix.CreateScale(scale));
                min = Vector3.Min(min, s.Center - new Vector3(s.Radius));
                max = Vector3.Max(max, s.Center + new Vector3(s.Radius));
            }
        }

        return new BoundingBox(min, max);
    }

    private void BuildRefinedMap()
    {
        buildingPositions = new List<Vector3>();
        worldObstacles = new List<WorldCollider>();

        BoundingBox localLandmarkBounds = GetExactLocalModelBounds(buildingModel, 0.8f);

        Vector2[] landmarkCoords =
        {
            new Vector2(-95f, -40f),
            new Vector2(105f, -55f),
            new Vector2(0f, -135f),
            new Vector2(-130f, 80f),
            new Vector2(135f, 70f)
        };

        foreach (Vector2 coord in landmarkCoords)
        {
            float groundY = terrain.GetHeightAt(coord.X, coord.Y);
            Vector3 pos = new Vector3(coord.X, groundY, coord.Y);
            buildingPositions.Add(pos);

            Vector3 worldMin = new Vector3(
                pos.X + localLandmarkBounds.Min.X - 1.2f,
                groundY - 30f,
                pos.Z + localLandmarkBounds.Min.Z - 1.2f
            );
            Vector3 worldMax = new Vector3(
                pos.X + localLandmarkBounds.Max.X + 1.2f,
                pos.Y + localLandmarkBounds.Max.Y,
                pos.Z + localLandmarkBounds.Max.Z + 1.2f
            );

            Vector3 size = worldMax - worldMin;
            worldObstacles.Add(new WorldCollider
            {
                Type = ObstacleType.Landmark,
                Position = (worldMin + worldMax) * 0.5f,
                Size = size,
                PrimaryColor = Color.Gray,
                Bounds = new BoundingBox(worldMin, worldMax)
            });
        }

        // Armored Shipping Containers
        AddObstacle(ObstacleType.ShippingContainer, -45f, 45f, new Vector3(22f, 9f, 8.5f), new Color(66, 86, 62));
        AddObstacle(ObstacleType.ShippingContainer, 52f, 35f, new Vector3(22f, 9f, 8.5f), new Color(138, 56, 46));
        AddObstacle(ObstacleType.ShippingContainer, -30f, -75f, new Vector3(8.5f, 9f, 22f), new Color(54, 74, 96));
        AddObstacle(ObstacleType.ShippingContainer, 45f, -85f, new Vector3(22f, 9f, 8.5f), new Color(66, 86, 62));
        AddObstacle(ObstacleType.ShippingContainer, -125f, -110f, new Vector3(22f, 9f, 8.5f), new Color(138, 56, 46));
        AddObstacle(ObstacleType.ShippingContainer, 120f, -120f, new Vector3(8.5f, 9f, 22f), new Color(54, 74, 96));

        // Concrete Jersey Barriers
        AddObstacle(ObstacleType.ConcreteBarrier, -14f, 125f, new Vector3(12f, 3.3f, 2.4f), new Color(145, 148, 150));
        AddObstacle(ObstacleType.ConcreteBarrier, 16f, 125f, new Vector3(12f, 3.3f, 2.4f), new Color(145, 148, 150));
        AddObstacle(ObstacleType.ConcreteBarrier, 0f, 15f, new Vector3(14f, 3.3f, 2.4f), new Color(145, 148, 150));
        AddObstacle(ObstacleType.ConcreteBarrier, -72f, 5f, new Vector3(2.4f, 3.3f, 14f), new Color(145, 148, 150));
        AddObstacle(ObstacleType.ConcreteBarrier, 76f, -10f, new Vector3(2.4f, 3.3f, 14f), new Color(145, 148, 150));
        AddObstacle(ObstacleType.ConcreteBarrier, -22f, -35f, new Vector3(12f, 3.3f, 2.4f), new Color(145, 148, 150));
        AddObstacle(ObstacleType.ConcreteBarrier, 28f, -45f, new Vector3(12f, 3.3f, 2.4f), new Color(145, 148, 150));

        // Sandbag Bunkers & Jumpable Supply Crates
        AddObstacle(ObstacleType.SandbagBunker, -28f, 92f, new Vector3(11f, 3.0f, 2.5f), new Color(172, 152, 112));
        AddObstacle(ObstacleType.SupplyCrate, -36f, 92f, new Vector3(4.5f, 3.8f, 4.5f), new Color(75, 88, 56));
        AddObstacle(ObstacleType.SandbagBunker, 32f, 88f, new Vector3(11f, 3.0f, 2.5f), new Color(172, 152, 112));
        AddObstacle(ObstacleType.SupplyCrate, 40f, 88f, new Vector3(4.5f, 3.8f, 4.5f), new Color(75, 88, 56));
        AddObstacle(ObstacleType.SupplyCrate, -5f, 42f, new Vector3(5.0f, 4.0f, 5.0f), new Color(82, 92, 62));
        AddObstacle(ObstacleType.SupplyCrate, 8f, -18f, new Vector3(5.0f, 4.0f, 5.0f), new Color(82, 92, 62));
        AddObstacle(ObstacleType.SandbagBunker, -60f, -65f, new Vector3(11f, 3.0f, 2.5f), new Color(172, 152, 112));
        AddObstacle(ObstacleType.SandbagBunker, 68f, -60f, new Vector3(11f, 3.0f, 2.5f), new Color(172, 152, 112));

        // Compound Perimeter Walls
        float wallEdge = Camera.MapLimit + 3f;
        float wallLen = wallEdge * 2f;
        AddObstacle(ObstacleType.PerimeterWall, 0f, -wallEdge, new Vector3(wallLen, 10f, 3f), new Color(110, 114, 118));
        AddObstacle(ObstacleType.PerimeterWall, 0f, wallEdge, new Vector3(wallLen, 10f, 3f), new Color(110, 114, 118));
        AddObstacle(ObstacleType.PerimeterWall, -wallEdge, 0f, new Vector3(3f, 10f, wallLen), new Color(110, 114, 118));
        AddObstacle(ObstacleType.PerimeterWall, wallEdge, 0f, new Vector3(3f, 10f, wallLen), new Color(110, 114, 118));
    }

    private void AddObstacle(ObstacleType type, float x, float z, Vector3 size, Color color)
    {
        float halfX = size.X * 0.5f;
        float halfZ = size.Z * 0.5f;
        float baseY = terrain.GetHeightAt(x, z);
        if (type != ObstacleType.PerimeterWall)
        {
            baseY = Math.Max(baseY, terrain.GetHeightAt(x - halfX, z - halfZ));
            baseY = Math.Max(baseY, terrain.GetHeightAt(x + halfX, z + halfZ));
        }
        else
        {
            baseY = 24f;
        }

        Vector3 center = new Vector3(x, baseY + size.Y * 0.5f - 0.5f, z);
        worldObstacles.Add(new WorldCollider
        {
            Type = type,
            Position = center,
            Size = size,
            PrimaryColor = color,
            Bounds = new BoundingBox(
                new Vector3(x - halfX, baseY - 25f, z - halfZ),
                new Vector3(x + halfX, baseY + size.Y - 0.5f, z + halfZ)
            )
        });
    }

    private void LoadCustomModels()
    {
        string contentDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Content.RootDirectory);
        List<string> compiledAssets = new List<string>();

        if (Directory.Exists(contentDir))
        {
            compiledAssets = Directory.GetFiles(contentDir, "*.xnb", SearchOption.AllDirectories)
                .Select(file => Path.GetRelativePath(contentDir, file))
                .Select(rel => Path.ChangeExtension(rel, null).Replace('\\', '/'))
                .Where(name => !string.Equals(name, "heightmap", StringComparison.OrdinalIgnoreCase)
                            && !string.Equals(name, "building", StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        string[] characterKeywords = { "character", "human", "swat", "soldier", "vanguard", "player", "enemy", "ybot", "xbot", "ch0", "ch1", "ch2", "ch3", "ch4" };
        string[] gunKeywords = { "gun", "weapon", "blaster", "rifle", "pistol", "smg", "ak", "m4", "sniper", "shotgun" };

        string matchedCharAsset = null;
        string matchedGunAsset = null;

        foreach (string asset in compiledAssets)
        {
            string lower = asset.ToLowerInvariant();
            if (!hasHumanModel && characterKeywords.Any(k => lower.Contains(k)) && TryLoadModel(asset, out Model mChar))
            {
                humanModel = mChar;
                hasHumanModel = true;
                matchedCharAsset = asset;
            }
            else if (!hasGunModel && gunKeywords.Any(k => lower.Contains(k)) && TryLoadModel(asset, out Model mGun))
            {
                gunModel = mGun;
                hasGunModel = true;
                matchedGunAsset = asset;
            }
        }

        foreach (string asset in compiledAssets)
        {
            if (asset == matchedCharAsset || asset == matchedGunAsset) continue;
            if (!TryLoadModel(asset, out Model extraModel)) continue;

            bool isSkinned = extraModel.Meshes.Any(m => m.Effects.Any(e => e is SkinnedEffect));
            if (!hasHumanModel && (isSkinned || hasGunModel))
            {
                humanModel = extraModel;
                hasHumanModel = true;
                matchedCharAsset = asset;
            }
            else if (!hasGunModel)
            {
                gunModel = extraModel;
                hasGunModel = true;
                matchedGunAsset = asset;
            }
            else if (!hasHumanModel)
            {
                humanModel = extraModel;
                hasHumanModel = true;
                matchedCharAsset = asset;
            }
        }
    }

    private bool TryLoadModel(string assetName, out Model loadedModel)
    {
        try
        {
            Model candidate = Content.Load<Model>(assetName);
            if (candidate != null && candidate.Meshes.Count > 0)
            {
                loadedModel = candidate;
                return true;
            }
        }
        catch { }
        loadedModel = null;
        return false;
    }

    private void CalibrateHumanScale()
    {
        Matrix[] bones = new Matrix[humanModel.Bones.Count];
        humanModel.CopyAbsoluteBoneTransformsTo(bones);

        float minY = float.MaxValue;
        float maxY = float.MinValue;

        foreach (ModelMesh mesh in humanModel.Meshes)
        {
            BoundingSphere s = mesh.BoundingSphere.Transform(bones[mesh.ParentBone.Index]);
            minY = Math.Min(minY, s.Center.Y - s.Radius);
            maxY = Math.Max(maxY, s.Center.Y + s.Radius);
        }

        float rawHeight = maxY - minY;
        if (rawHeight > 0.001f)
        {
            humanScale = 6.5f / rawHeight;
            humanYOffset = -minY * humanScale;
        }
    }

    private void CalibrateGunScale()
    {
        Matrix[] bones = new Matrix[gunModel.Bones.Count];
        gunModel.CopyAbsoluteBoneTransformsTo(bones);

        float maxRadius = 0.001f;
        foreach (ModelMesh mesh in gunModel.Meshes)
        {
            BoundingSphere s = mesh.BoundingSphere.Transform(bones[mesh.ParentBone.Index]);
            maxRadius = Math.Max(maxRadius, s.Radius);
        }

        gunWorldScale = 1.2f / maxRadius;
        gunFirstPersonScale = 0.55f / maxRadius;
    }

    private void StartMission(int number)
    {
        missionNumber = number;
        screenState = GameScreenState.Playing;
        enemiesKilled = 0;
        missionTimer = 0f;
        PlayerHealth = 100;
        currentMag = MagCapacity;
        reserveAmmo = 120;
        isReloading = false;
        reloadTimer = 0f;
        bullets.Clear();
        supplyDrops.Clear();

        float spawnY = terrain.GetHeightAt(0f, 165f);
        camera.Respawn(new Vector3(0f, spawnY, 165f));
        prevPlayerFeet = camera.PlayerPosition;

        enemies.Clear();
        totalMissionEnemies = Math.Min(5 + number, 12);

        for (int i = 0; i < totalMissionEnemies; i++)
        {
            Vector3 spawnPos = Vector3.Zero;
            for (int attempt = 0; attempt < 25; attempt++)
            {
                float rx = rng.Next(-175, 175);
                float rz = rng.Next(-185, 35);
                float ry = terrain.GetHeightAt(rx, rz);
                Vector3 candidate = new Vector3(rx, ry, rz);

                BoundingBox testBox = new BoundingBox(
                    new Vector3(rx - 3f, ry, rz - 3f),
                    new Vector3(rx + 3f, ry + 6f, rz + 3f)
                );

                bool blocked = worldObstacles.Any(o => testBox.Intersects(o.Bounds));
                if (!blocked)
                {
                    spawnPos = candidate;
                    break;
                }
            }
            enemies.Add(new Enemy(spawnPos, missionNumber, i));
        }

        ShowStatusBanner($"MISSION {missionNumber} - ELIMINATE ALL HOSTILES", 3.0f);
    }

    private void BeginReload()
    {
        if (isReloading || currentMag >= MagCapacity || reserveAmmo <= 0) return;
        isReloading = true;
        reloadTimer = ReloadDuration;
        sound.PlayReload();
    }

    private void ShowStatusBanner(string text, float duration)
    {
        statusBannerText = text;
        statusBannerTimer = duration;
    }

    protected override void Update(GameTime gameTime)
    {
        var keyboard = Keyboard.GetState();
        var mouse = Mouse.GetState();
        float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;

        if (keyboard.IsKeyDown(Keys.Escape)) Exit();

        if (keyboard.IsKeyDown(Keys.M) && prevKeyboard.IsKeyUp(Keys.M))
        {
            sound.IsMuted = !sound.IsMuted;
            ShowStatusBanner(sound.IsMuted ? "AUDIO MUTED" : "AUDIO ENABLED", 1.8f);
        }

        // --- 1. MAIN MENU SCREEN ---
        if (screenState == GameScreenState.MainMenu)
        {
            IsMouseVisible = true;
            camera.UpdateMenuOrbit(gameTime);

            bool clicked = mouse.LeftButton == ButtonState.Pressed && prevMouse.LeftButton == ButtonState.Released;
            bool enterPressed = keyboard.IsKeyDown(Keys.Enter) && prevKeyboard.IsKeyUp(Keys.Enter);

            if (enterPressed || (clicked && deployButtonRect.Contains(mouse.Position)))
            {
                sound.PlayPickup();
                StartMission(1);
            }
            else if (clicked && povButtonRect.Contains(mouse.Position))
            {
                camera.IsThirdPerson = !camera.IsThirdPerson;
                sound.PlayEmptyClick();
            }
            else if (clicked && audioButtonRect.Contains(mouse.Position))
            {
                sound.IsMuted = !sound.IsMuted;
                sound.PlayEmptyClick();
            }
            else if (clicked && quitButtonRect.Contains(mouse.Position))
            {
                Exit();
            }

            prevKeyboard = keyboard;
            prevMouse = mouse;
            base.Update(gameTime);
            return;
        }

        // --- 2. PAUSE MENU SCREEN ('P' key) ---
        if (screenState == GameScreenState.Paused)
        {
            IsMouseVisible = true;
            camera.Update(gameTime, IsActive, worldObstacles, true);

            bool pPressed = keyboard.IsKeyDown(Keys.P) && prevKeyboard.IsKeyUp(Keys.P);
            bool clicked = mouse.LeftButton == ButtonState.Pressed && prevMouse.LeftButton == ButtonState.Released;

            if (pPressed || (clicked && deployButtonRect.Contains(mouse.Position)))
            {
                screenState = GameScreenState.Playing;
            }
            else if (clicked && povButtonRect.Contains(mouse.Position))
            {
                camera.IsThirdPerson = !camera.IsThirdPerson;
                sound.PlayEmptyClick();
            }
            else if (clicked && audioButtonRect.Contains(mouse.Position))
            {
                sound.IsMuted = !sound.IsMuted;
                sound.PlayEmptyClick();
            }
            else if (clicked && quitButtonRect.Contains(mouse.Position))
            {
                screenState = GameScreenState.MainMenu;
            }

            prevKeyboard = keyboard;
            prevMouse = mouse;
            base.Update(gameTime);
            return;
        }

        // --- 3. MISSION COMPLETE POPUP ---
        if (screenState == GameScreenState.MissionComplete)
        {
            camera.Update(gameTime, IsActive, worldObstacles, true);
            IsMouseVisible = true;

            bool enterPressed = keyboard.IsKeyDown(Keys.Enter) && prevKeyboard.IsKeyUp(Keys.Enter);
            bool clickedNext = mouse.LeftButton == ButtonState.Pressed
                            && prevMouse.LeftButton == ButtonState.Released
                            && nextMissionButtonRect.Contains(mouse.Position);

            if (enterPressed || clickedNext)
            {
                sound.PlayPickup();
                StartMission(missionNumber + 1);
            }

            prevKeyboard = keyboard;
            prevMouse = mouse;
            base.Update(gameTime);
            return;
        }

        // --- 4. ACTIVE COMBAT GAMEPLAY ---
        if (keyboard.IsKeyDown(Keys.P) && prevKeyboard.IsKeyUp(Keys.P))
        {
            camera.ForceUnlockMouse();
            screenState = GameScreenState.Paused;
            prevKeyboard = keyboard;
            prevMouse = mouse;
            base.Update(gameTime);
            return;
        }

        missionTimer += deltaTime;
        if (hitMarkerTimer > 0f) hitMarkerTimer -= deltaTime;
        if (damageFlashTimer > 0f) damageFlashTimer -= deltaTime;
        if (muzzleFlashTimer > 0f) muzzleFlashTimer -= deltaTime;
        if (statusBannerTimer > 0f) statusBannerTimer -= deltaTime;

        camera.Update(gameTime, IsActive, worldObstacles, false);
        IsMouseVisible = !camera.IsMouseLocked;

        if (keyboard.IsKeyDown(Keys.R) && prevKeyboard.IsKeyUp(Keys.R))
        {
            BeginReload();
        }

        if (isReloading)
        {
            reloadTimer -= deltaTime;
            if (reloadTimer <= 0f)
            {
                int needed = MagCapacity - currentMag;
                int loaded = Math.Min(needed, reserveAmmo);
                currentMag += loaded;
                reserveAmmo -= loaded;
                isReloading = false;
            }
        }

        float horizontalMoved = Vector2.Distance(
            new Vector2(prevPlayerFeet.X, prevPlayerFeet.Z),
            new Vector2(camera.PlayerPosition.X, camera.PlayerPosition.Z)
        );
        prevPlayerFeet = camera.PlayerPosition;

        if (horizontalMoved > 0.05f && deltaTime > 0f)
        {
            float animSpeed = camera.IsSprinting ? 14f : 10f;
            playerWalkTimer += deltaTime * animSpeed;
            playerLegSwing = (float)Math.Sin(playerWalkTimer) * (camera.IsSprinting ? 0.65f : 0.45f);
        }
        else
        {
            playerWalkTimer = 0f;
            playerLegSwing = MathHelper.Lerp(playerLegSwing, 0f, MathHelper.Clamp(12f * deltaTime, 0f, 1f));
        }

        if (camera.IsMouseLocked && mouse.LeftButton == ButtonState.Pressed && prevMouse.LeftButton == ButtonState.Released)
        {
            if (isReloading)
            {
                sound.PlayEmptyClick();
            }
            else if (currentMag <= 0)
            {
                sound.PlayEmptyClick();
                BeginReload();
            }
            else
            {
                currentMag--;
                muzzleFlashTimer = 0.05f;
                sound.PlayPlayerShot();
                camera.TriggerRecoil();

                Vector3 aimPoint = camera.Position + (camera.AimDirection * 250f);
                Vector3 muzzleOrigin = camera.IsThirdPerson
                    ? camera.PlayerPosition + new Vector3(0, 4.6f, 0) + (camera.Forward * 2.2f)
                    : camera.Position + (camera.Forward * 1.8f);

                Vector3 bulletDir = Vector3.Normalize(aimPoint - muzzleOrigin);

                bullets.Add(new Bullet
                {
                    Position = muzzleOrigin,
                    Velocity = bulletDir * 450f,
                    IsEnemy = false,
                    LifeTime = 1.5f
                });

                if (currentMag == 0 && reserveAmmo > 0)
                {
                    BeginReload();
                }
            }
        }

        prevMouse = mouse;
        prevKeyboard = keyboard;

        for (int i = bullets.Count - 1; i >= 0; i--)
        {
            Vector3 oldPos = bullets[i].Position;
            Vector3 moveStep = bullets[i].Velocity * deltaTime;
            bullets[i].Position += moveStep;
            bullets[i].LifeTime -= deltaTime;
            bool hitSomething = false;

            float stepLen = moveStep.Length();
            if (stepLen > 0.001f)
            {
                Ray bulletRay = new Ray(oldPos, moveStep / stepLen);
                foreach (WorldCollider obs in worldObstacles)
                {
                    float? dist = bulletRay.Intersects(obs.Bounds);
                    if (dist.HasValue && dist.Value <= stepLen)
                    {
                        hitSomething = true;
                        break;
                    }
                }
            }

            if (!hitSomething && bullets[i].Position.Y < terrain.GetHeightAt(bullets[i].Position.X, bullets[i].Position.Z))
            {
                hitSomething = true;
            }
            else if (!hitSomething && bullets[i].IsEnemy)
            {
                Vector3 playerChest = camera.PlayerPosition + new Vector3(0, 4.5f, 0);
                if (Vector3.Distance(bullets[i].Position, playerChest) < 4.2f)
                {
                    PlayerHealth -= 10;
                    damageFlashTimer = 0.25f;
                    hitSomething = true;
                }
            }
            else if (!hitSomething)
            {
                for (int e = enemies.Count - 1; e >= 0; e--)
                {
                    if (bullets[i].Hitbox.Intersects(enemies[e].Hitbox))
                    {
                        enemies[e].Health--;
                        sound.PlayHitMarker();
                        hitMarkerTimer = 0.16f;
                        hitMarkerKill = enemies[e].Health <= 0;

                        if (enemies[e].Health <= 0)
                        {
                            Vector3 dropPos = enemies[e].Position;
                            enemies.RemoveAt(e);
                            enemiesKilled++;
                            totalScore += 100;

                            if (rng.NextDouble() < 0.70)
                            {
                                supplyDrops.Add(new SupplyDrop
                                {
                                    Position = dropPos + new Vector3(0f, 1.4f, 0f),
                                    IsMedkit = PlayerHealth < 70 ? rng.NextDouble() < 0.65 : rng.NextDouble() < 0.35
                                });
                            }
                        }
                        hitSomething = true;
                        break;
                    }
                }
            }

            if (hitSomething || bullets[i].LifeTime <= 0)
            {
                bullets.RemoveAt(i);
            }
        }

        int bulletsBeforeAi = bullets.Count;
        foreach (Enemy enemy in enemies)
        {
            enemy.Update(gameTime, camera.PlayerPosition, terrain, bullets, worldObstacles);
        }
        if (bullets.Count > bulletsBeforeAi)
        {
            Bullet newest = bullets[bullets.Count - 1];
            float dist = Vector3.Distance(camera.PlayerPosition, newest.Position);
            sound.PlayEnemyShot(dist);
        }

        for (int i = supplyDrops.Count - 1; i >= 0; i--)
        {
            supplyDrops[i].SpinAngle += deltaTime * 2.8f;
            supplyDrops[i].LifeTime -= deltaTime;

            if (Vector3.Distance(camera.PlayerPosition, supplyDrops[i].Position) < 5.5f)
            {
                if (supplyDrops[i].IsMedkit)
                {
                    PlayerHealth = Math.Min(100, PlayerHealth + 25);
                    ShowStatusBanner("+25 HEALTH RESTORED", 1.8f);
                }
                else
                {
                    reserveAmmo += 60;
                    ShowStatusBanner("+60 RESERVE AMMO", 1.8f);
                }
                sound.PlayPickup();
                supplyDrops.RemoveAt(i);
                continue;
            }

            if (supplyDrops[i].LifeTime <= 0f)
            {
                supplyDrops.RemoveAt(i);
            }
        }

        if (enemies.Count == 0 && screenState == GameScreenState.Playing)
        {
            totalScore += Math.Max(0, 500 - (int)(missionTimer * 5f));
            screenState = GameScreenState.MissionComplete;
            bullets.Clear();
            camera.ForceUnlockMouse();
            sound.PlayPickup();
        }

        if (PlayerHealth <= 0)
        {
            ShowStatusBanner("KIA - REDEPLOYING TO SECTOR", 2.5f);
            StartMission(missionNumber);
        }

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.SkyBlue);
        GraphicsDevice.DepthStencilState = DepthStencilState.Default;
        GraphicsDevice.RasterizerState = RasterizerState.CullNone;
        GraphicsDevice.BlendState = BlendState.Opaque;

        terrain.Draw(GraphicsDevice, camera.View, camera.Projection);

        // Draw Solid Landmarks
        foreach (Vector3 pos in buildingPositions)
        {
            foreach (ModelMesh mesh in buildingModel.Meshes)
            {
                foreach (Effect effect in mesh.Effects)
                {
                    if (effect is BasicEffect basicEffect)
                    {
                        basicEffect.World = Matrix.CreateScale(0.8f) * Matrix.CreateTranslation(pos);
                        basicEffect.View = camera.View;
                        basicEffect.Projection = camera.Projection;
                        basicEffect.EnableDefaultLighting();
                        basicEffect.DiffuseColor = Color.White.ToVector3();
                        basicEffect.FogEnabled = true;
                        basicEffect.FogColor = Color.SkyBlue.ToVector3();
                        basicEffect.FogStart = 180f;
                        basicEffect.FogEnd = 650f;
                    }
                }
                mesh.Draw();
            }
        }

        Enemy.DrawObstacles(GraphicsDevice, worldObstacles, camera.View, camera.Projection);
        DrawSupplyDrops();

        if (screenState != GameScreenState.MainMenu)
        {
            foreach (Enemy enemy in enemies)
            {
                enemy.Draw(GraphicsDevice, humanModel, gunModel, hasHumanModel, hasGunModel, humanScale, humanYOffset, gunWorldScale, camera.View, camera.Projection);
            }

            if (bullets.Count > 0)
            {
                laserEffect.View = camera.View;
                laserEffect.Projection = camera.Projection;
                laserEffect.World = Matrix.Identity;

                foreach (EffectPass pass in laserEffect.CurrentTechnique.Passes)
                {
                    pass.Apply();
                    foreach (Bullet bullet in bullets)
                    {
                        Color tracerColor = bullet.IsEnemy ? Color.OrangeRed : Color.White;
                        VertexPositionColor[] vertices = new VertexPositionColor[2];
                        vertices[0] = new VertexPositionColor(bullet.Position, tracerColor);
                        vertices[1] = new VertexPositionColor(bullet.Position - (bullet.Velocity * 0.05f), tracerColor);
                        GraphicsDevice.DrawUserPrimitives(PrimitiveType.LineList, vertices, 0, 1);
                    }
                }
            }

            if (camera.IsThirdPerson)
            {
                Matrix yawRot = Matrix.CreateRotationY(camera.Yaw);
                Vector3 flatForward = Vector3.Transform(Vector3.Forward, yawRot);
                float playerRotationY = (float)Math.Atan2(flatForward.X, flatForward.Z);

                Enemy.DrawCharacterAndGun(
                    GraphicsDevice,
                    humanModel,
                    gunModel,
                    hasHumanModel,
                    hasGunModel,
                    humanScale,
                    humanYOffset,
                    gunWorldScale,
                    camera.PlayerPosition,
                    playerRotationY,
                    flatForward,
                    playerLegSwing,
                    true,
                    camera.View,
                    camera.Projection
                );
            }
            else
            {
                GraphicsDevice.Clear(ClearOptions.DepthBuffer, Color.Transparent, 1f, 0);
                GraphicsDevice.DepthStencilState = DepthStencilState.Default;

                float reloadDrop = isReloading ? (float)Math.Sin((1f - reloadTimer / ReloadDuration) * Math.PI) * 0.35f : 0f;

                Vector3 hipOffset = new Vector3(
                    0.55f + camera.WeaponSway.X,
                    -0.46f - camera.WeaponSway.Y - reloadDrop,
                    -1.35f + camera.RecoilOffset
                );

                // Centered Aim Down Sights (ADS) alignment when holding Right Mouse Button
                Vector3 adsOffset = new Vector3(
                    0.0f + camera.WeaponSway.X * 0.25f,
                    -0.32f - camera.WeaponSway.Y * 0.25f - reloadDrop,
                    -1.08f + camera.RecoilOffset * 0.7f
                );

                Vector3 gunOffset = Vector3.Lerp(hipOffset, adsOffset, camera.AimLerp);

                if (hasGunModel && gunModel != null)
                {
                    Matrix[] gunBones = new Matrix[gunModel.Bones.Count];
                    gunModel.CopyAbsoluteBoneTransformsTo(gunBones);

                    foreach (ModelMesh mesh in gunModel.Meshes)
                    {
                        Matrix localTransform = gunBones[mesh.ParentBone.Index]
                                              * Matrix.CreateScale(gunFirstPersonScale)
                                              * Matrix.CreateRotationZ(reloadDrop * 1.1f)
                                              * Matrix.CreateTranslation(gunOffset);

                        foreach (Effect effect in mesh.Effects)
                        {
                            if (effect is IEffectMatrices matrices)
                            {
                                matrices.World = localTransform * Matrix.Invert(camera.View);
                                matrices.View = camera.View;
                                matrices.Projection = camera.Projection;
                            }
                            if (effect is IEffectLights lights) lights.EnableDefaultLighting();
                        }
                        mesh.Draw();
                    }
                }
                else
                {
                    Matrix localTransform = Matrix.CreateScale(0.75f)
                                          * Matrix.CreateRotationY(MathHelper.Pi)
                                          * Matrix.CreateRotationZ(reloadDrop * 1.1f)
                                          * Matrix.CreateTranslation(gunOffset);
                    Enemy.DrawFirstPersonRifle(GraphicsDevice, localTransform * Matrix.Invert(camera.View), camera.View, camera.Projection);
                }
            }
        }

        _spriteBatch.Begin();
        int screenW = GraphicsDevice.Viewport.Width;
        int screenH = GraphicsDevice.Viewport.Height;
        int cx = screenW / 2;
        int cy = screenH / 2;

        if (screenState == GameScreenState.MainMenu)
        {
            DrawMainMenu(screenW, screenH, cx, cy);
        }
        else
        {
            DrawCombatHud(screenW, screenH, cx, cy);

            if (screenState == GameScreenState.Paused)
            {
                DrawPauseMenu(screenW, screenH, cx, cy);
            }
            else if (screenState == GameScreenState.MissionComplete)
            {
                DrawMissionCompletePopup(screenW, screenH, cx, cy);
            }
        }

        _spriteBatch.End();

        base.Draw(gameTime);
    }

    private void DrawSupplyDrops()
    {
        if (supplyDrops.Count == 0) return;

        laserEffect.View = camera.View;
        laserEffect.Projection = camera.Projection;

        foreach (SupplyDrop drop in supplyDrops)
        {
            float bob = (float)Math.Sin(drop.SpinAngle * 1.5f) * 0.35f;
            Vector3 center = drop.Position + new Vector3(0f, bob, 0f);
            Color c = drop.IsMedkit ? Color.LimeGreen : Color.Cyan;

            laserEffect.World = Matrix.CreateRotationY(drop.SpinAngle) * Matrix.CreateTranslation(center);
            foreach (EffectPass pass in laserEffect.CurrentTechnique.Passes)
            {
                pass.Apply();
                VertexPositionColor[] boxLines = new VertexPositionColor[]
                {
                    new(new Vector3(-1f, -1f, -1f), c), new(new Vector3(1f, 1f, 1f), c),
                    new(new Vector3(1f, -1f, -1f), c), new(new Vector3(-1f, 1f, 1f), c),
                    new(new Vector3(-1f, -1f, 1f), c), new(new Vector3(1f, 1f, -1f), c),
                    new(new Vector3(1f, -1f, 1f), c), new(new Vector3(-1f, 1f, -1f), c),
                    new(new Vector3(0f, -1.2f, 0f), Color.White), new(new Vector3(0f, 1.2f, 0f), Color.White)
                };
                GraphicsDevice.DrawUserPrimitives(PrimitiveType.LineList, boxLines, 0, 5);
            }
        }
    }

    private void DrawMainMenu(int screenW, int screenH, int cx, int cy)
    {
        _spriteBatch.Draw(pixelTexture, new Rectangle(0, 0, screenW, screenH), Color.Black * 0.45f);

        int panelW = 520;
        int panelH = 385;
        int panelX = cx - panelW / 2;
        int panelY = cy - panelH / 2;

        _spriteBatch.Draw(pixelTexture, new Rectangle(panelX - 3, panelY - 3, panelW + 6, panelH + 6), Color.Gold);
        _spriteBatch.Draw(pixelTexture, new Rectangle(panelX, panelY, panelW, panelH), new Color(16, 20, 26) * 0.94f);
        _spriteBatch.Draw(pixelTexture, new Rectangle(panelX, panelY, panelW, 64), new Color(28, 42, 34));

        DrawCenteredBitmapText("BATTLEGROUND 3D", cx, panelY + 14, 3, Color.Gold);
        DrawCenteredBitmapText("TACTICAL STRIKE OPERATIONS", cx, panelY + 42, 2, Color.LightGray);

        int btnW = 360;
        int btnH = 38;
        int btnX = cx - btnW / 2;
        Point mousePos = Mouse.GetState().Position;

        deployButtonRect = new Rectangle(btnX, panelY + 84, btnW, btnH);
        povButtonRect = new Rectangle(btnX, panelY + 132, btnW, btnH);
        audioButtonRect = new Rectangle(btnX, panelY + 180, btnW, btnH);
        quitButtonRect = new Rectangle(btnX, panelY + 228, btnW, btnH);

        DrawMenuButton(deployButtonRect, "DEPLOY TO MISSION [ENTER]", deployButtonRect.Contains(mousePos), new Color(46, 130, 62), Color.LimeGreen);
        DrawMenuButton(povButtonRect, camera.IsThirdPerson ? "POV: THIRD PERSON" : "POV: FIRST PERSON", povButtonRect.Contains(mousePos), new Color(44, 62, 80), Color.SteelBlue);
        DrawMenuButton(audioButtonRect, sound.IsMuted ? "AUDIO: MUTED [M]" : "AUDIO: ON [M]", audioButtonRect.Contains(mousePos), new Color(44, 62, 80), Color.SteelBlue);
        DrawMenuButton(quitButtonRect, "QUIT TO DESKTOP [ESC]", quitButtonRect.Contains(mousePos), new Color(110, 42, 42), Color.IndianRed);

        _spriteBatch.Draw(pixelTexture, new Rectangle(panelX + 18, panelY + 282, panelW - 36, 86), Color.Black * 0.45f);
        DrawCenteredBitmapText("CONTROLS BRIEFING", cx, panelY + 290, 2, Color.Gold);
        DrawCenteredBitmapText("WASD: MOVE | SHIFT: SPRINT | SPACE: JUMP", cx, panelY + 314, 1, Color.Silver);
        DrawCenteredBitmapText("LMB: FIRE | RMB (HOLD): AIM | ALT: UNLOCK CURSOR", cx, panelY + 330, 1, Color.Silver);
        DrawCenteredBitmapText("R: RELOAD | V: SWITCH 1ST/3RD POV | P: PAUSE", cx, panelY + 346, 1, Color.Silver);
    }

    private void DrawPauseMenu(int screenW, int screenH, int cx, int cy)
    {
        _spriteBatch.Draw(pixelTexture, new Rectangle(0, 0, screenW, screenH), Color.Black * 0.6f);

        int panelW = 420;
        int panelH = 275;
        int panelX = cx - panelW / 2;
        int panelY = cy - panelH / 2;

        _spriteBatch.Draw(pixelTexture, new Rectangle(panelX - 3, panelY - 3, panelW + 6, panelH + 6), Color.Gold);
        _spriteBatch.Draw(pixelTexture, new Rectangle(panelX, panelY, panelW, panelH), new Color(16, 20, 26) * 0.96f);
        DrawCenteredBitmapText("TACTICAL PAUSE", cx, panelY + 18, 3, Color.Gold);

        int btnW = 320;
        int btnH = 38;
        int btnX = cx - btnW / 2;
        Point mousePos = Mouse.GetState().Position;

        deployButtonRect = new Rectangle(btnX, panelY + 64, btnW, btnH);
        povButtonRect = new Rectangle(btnX, panelY + 112, btnW, btnH);
        audioButtonRect = new Rectangle(btnX, panelY + 160, btnW, btnH);
        quitButtonRect = new Rectangle(btnX, panelY + 208, btnW, btnH);

        DrawMenuButton(deployButtonRect, "RESUME MISSION [P]", deployButtonRect.Contains(mousePos), new Color(46, 130, 62), Color.LimeGreen);
        DrawMenuButton(povButtonRect, camera.IsThirdPerson ? "POV: THIRD PERSON" : "POV: FIRST PERSON", povButtonRect.Contains(mousePos), new Color(44, 62, 80), Color.SteelBlue);
        DrawMenuButton(audioButtonRect, sound.IsMuted ? "AUDIO: MUTED [M]" : "AUDIO: ON [M]", audioButtonRect.Contains(mousePos), new Color(44, 62, 80), Color.SteelBlue);
        DrawMenuButton(quitButtonRect, "ABORT TO MAIN MENU", quitButtonRect.Contains(mousePos), new Color(110, 42, 42), Color.IndianRed);
    }

    private void DrawMenuButton(Rectangle rect, string label, bool hovered, Color baseColor, Color hoverColor)
    {
        _spriteBatch.Draw(pixelTexture, rect, hovered ? hoverColor : baseColor);
        DrawCenteredBitmapText(label, rect.Center.X, rect.Y + (rect.Height - 14) / 2, 2, Color.White);
    }

    private void DrawCombatHud(int screenW, int screenH, int cx, int cy)
    {
        // Floating Enemy Health Bars above damaged hostiles
        foreach (Enemy enemy in enemies)
        {
            if (enemy.Health >= enemy.MaxHealth) continue;
            Vector3 headWorld = enemy.Position + new Vector3(0f, 7.4f, 0f);
            Vector3 projected = GraphicsDevice.Viewport.Project(headWorld, camera.Projection, camera.View, Matrix.Identity);
            if (projected.Z > 0f && projected.Z < 1f)
            {
                int barW = 46;
                int bx = (int)projected.X - barW / 2;
                int by = (int)projected.Y;
                float hpPct = Math.Clamp((float)enemy.Health / enemy.MaxHealth, 0f, 1f);
                _spriteBatch.Draw(pixelTexture, new Rectangle(bx - 1, by - 1, barW + 2, 7), Color.Black * 0.75f);
                _spriteBatch.Draw(pixelTexture, new Rectangle(bx, by, (int)(barW * hpPct), 5), Color.OrangeRed);
            }
        }

        // Red screen edge flash when taking damage
        if (damageFlashTimer > 0f)
        {
            float alpha = (damageFlashTimer / 0.25f) * 0.35f;
            _spriteBatch.Draw(pixelTexture, new Rectangle(0, 0, screenW, 18), Color.Red * alpha);
            _spriteBatch.Draw(pixelTexture, new Rectangle(0, screenH - 18, screenW, 18), Color.Red * alpha);
            _spriteBatch.Draw(pixelTexture, new Rectangle(0, 0, 18, screenH), Color.Red * alpha);
            _spriteBatch.Draw(pixelTexture, new Rectangle(screenW - 18, 0, 18, screenH), Color.Red * alpha);
        }

        // Dynamic Crosshair, ADS Reticle, Muzzle Flash & Hitmarker
        if (screenState == GameScreenState.Playing && camera.IsMouseLocked)
        {
            if (muzzleFlashTimer > 0f && !camera.IsThirdPerson)
            {
                int flashX = (int)MathHelper.Lerp(cx + 95, cx, camera.AimLerp);
                int flashY = (int)MathHelper.Lerp(cy + 55, cy + 12, camera.AimLerp);
                _spriteBatch.Draw(pixelTexture, new Rectangle(flashX - 10, flashY - 10, 22, 22), Color.Gold * 0.42f);
            }

            float hipGap = camera.IsSprinting ? 14f : (6f + camera.RecoilOffset * 28f);
            int gap = (int)MathHelper.Lerp(hipGap, 3f, camera.AimLerp);
            int len = (int)MathHelper.Lerp(7f, 5f, camera.AimLerp);
            Color crossColor = camera.IsAiming ? Color.Cyan : Color.White;

            _spriteBatch.Draw(pixelTexture, new Rectangle(cx - gap - len, cy - 1, len, 2), crossColor);
            _spriteBatch.Draw(pixelTexture, new Rectangle(cx + gap, cy - 1, len, 2), crossColor);
            _spriteBatch.Draw(pixelTexture, new Rectangle(cx - 1, cy - gap - len, 2, len), crossColor);
            _spriteBatch.Draw(pixelTexture, new Rectangle(cx - 1, cy + gap, 2, len), crossColor);

            if (camera.IsAiming)
            {
                _spriteBatch.Draw(pixelTexture, new Rectangle(cx - 1, cy - 1, 2, 2), Color.Red);
            }

            if (hitMarkerTimer > 0f)
            {
                Color hmColor = hitMarkerKill ? Color.Red : Color.White;
                for (int d = 4; d <= 10; d++)
                {
                    _spriteBatch.Draw(pixelTexture, new Rectangle(cx - d, cy - d, 2, 2), hmColor);
                    _spriteBatch.Draw(pixelTexture, new Rectangle(cx + d - 1, cy - d, 2, 2), hmColor);
                    _spriteBatch.Draw(pixelTexture, new Rectangle(cx - d, cy + d - 1, 2, 2), hmColor);
                    _spriteBatch.Draw(pixelTexture, new Rectangle(cx + d - 1, cy + d - 1, 2, 2), hmColor);
                }
            }

            if (isReloading)
            {
                float progress = 1f - (reloadTimer / ReloadDuration);
                int rW = 90;
                _spriteBatch.Draw(pixelTexture, new Rectangle(cx - rW / 2, cy + 22, rW, 6), Color.Black * 0.7f);
                _spriteBatch.Draw(pixelTexture, new Rectangle(cx - rW / 2, cy + 22, (int)(rW * progress), 6), Color.Gold);
                DrawCenteredBitmapText("RELOADING", cx, cy + 32, 1, Color.Gold);
            }
        }
        else if (screenState == GameScreenState.Playing && !camera.IsMouseLocked)
        {
            DrawCenteredBitmapText("CLICK SCREEN TO LOCK AIM [ALT: UNLOCK | P: PAUSE]", cx, cy - 30, 2, Color.Yellow);
        }

        // Top-Left Mission, Hostiles & Score Banner
        _spriteBatch.Draw(pixelTexture, new Rectangle(16, 16, 255, 62), Color.Black * 0.58f);
        DrawBitmapText($"MISSION {missionNumber}  SCORE:{totalScore}", 26, 24, 2, Color.Gold);
        DrawBitmapText($"HOSTILES: {enemies.Count}/{totalMissionEnemies}", 26, 42, 2, Color.White);
        DrawBitmapText(camera.IsThirdPerson ? "VIEW: 3RD PERSON [V]" : "VIEW: 1ST PERSON [V]", 26, 60, 1, Color.LightSkyBlue);

        if (statusBannerTimer > 0f && !string.IsNullOrEmpty(statusBannerText))
        {
            DrawCenteredBitmapText(statusBannerText, cx, 88, 2, Color.Gold);
        }

        DrawTacticalRadar(screenW);

        // Bottom-Left Health Bar
        int barWidth = 210;
        int healthWidth = (int)(barWidth * Math.Max(0, PlayerHealth) / 100f);
        _spriteBatch.Draw(pixelTexture, new Rectangle(20, screenH - 56, barWidth, 36), Color.Black * 0.6f);
        DrawBitmapText($"HP {PlayerHealth}", 28, screenH - 50, 1, Color.White);
        _spriteBatch.Draw(pixelTexture, new Rectangle(28, screenH - 36, barWidth - 16, 10), Color.DarkSlateGray);
        _spriteBatch.Draw(pixelTexture, new Rectangle(28, screenH - 36, Math.Max(0, healthWidth - 16), 10), PlayerHealth > 30 ? Color.LimeGreen : Color.Red);

        // Bottom-Right Weapon & Ammo Counter
        _spriteBatch.Draw(pixelTexture, new Rectangle(screenW - 220, screenH - 56, 200, 36), Color.Black * 0.6f);
        DrawBitmapText(camera.IsAiming ? "M4A1 [ADS ZOOM]" : "M4A1 TACTICAL", screenW - 210, screenH - 50, 1, camera.IsAiming ? Color.Cyan : Color.Silver);
        Color ammoColor = currentMag <= 7 ? Color.OrangeRed : Color.White;
        DrawBitmapText($"AMMO {currentMag}/{reserveAmmo}", screenW - 210, screenH - 36, 2, ammoColor);
    }

    private void DrawTacticalRadar(int screenW)
    {
        int radarSize = 132;
        int radarX = screenW - radarSize - 16;
        int radarY = 16;
        int centerX = radarX + radarSize / 2;
        int centerY = radarY + radarSize / 2;
        float scale = (radarSize * 0.5f) / Camera.MapLimit;

        _spriteBatch.Draw(pixelTexture, new Rectangle(radarX - 2, radarY - 2, radarSize + 4, radarSize + 4), Color.Gold * 0.8f);
        _spriteBatch.Draw(pixelTexture, new Rectangle(radarX, radarY, radarSize, radarSize), new Color(12, 18, 16) * 0.82f);

        foreach (WorldCollider obs in worldObstacles)
        {
            if (obs.Type == ObstacleType.PerimeterWall) continue;
            int ox = centerX + (int)(obs.Position.X * scale);
            int oz = centerY + (int)(obs.Position.Z * scale);
            int ow = Math.Max(3, (int)(obs.Size.X * scale));
            int oh = Math.Max(3, (int)(obs.Size.Z * scale));
            Color c = obs.Type == ObstacleType.Landmark ? Color.LightBlue * 0.8f : Color.Gray * 0.75f;
            _spriteBatch.Draw(pixelTexture, new Rectangle(ox - ow / 2, oz - oh / 2, ow, oh), c);
        }

        foreach (SupplyDrop drop in supplyDrops)
        {
            int dx = centerX + (int)(drop.Position.X * scale);
            int dz = centerY + (int)(drop.Position.Z * scale);
            _spriteBatch.Draw(pixelTexture, new Rectangle(dx - 2, dz - 2, 4, 4), drop.IsMedkit ? Color.LimeGreen : Color.Cyan);
        }

        foreach (Enemy enemy in enemies)
        {
            int ex = centerX + (int)(enemy.Position.X * scale);
            int ez = centerY + (int)(enemy.Position.Z * scale);
            _spriteBatch.Draw(pixelTexture, new Rectangle(ex - 2, ez - 2, 5, 5), Color.Red);
        }

        int px = centerX + (int)(camera.PlayerPosition.X * scale);
        int pz = centerY + (int)(camera.PlayerPosition.Z * scale);
        Matrix yawRot = Matrix.CreateRotationY(camera.Yaw);
        Vector3 flatForward = Vector3.Transform(Vector3.Forward, yawRot);

        _spriteBatch.Draw(pixelTexture, new Rectangle(px - 2, pz - 2, 5, 5), Color.Yellow);
        _spriteBatch.Draw(pixelTexture, new Rectangle(px + (int)(flatForward.X * 7f) - 1, pz + (int)(flatForward.Z * 7f) - 1, 3, 3), Color.White);
    }

    private void DrawMissionCompletePopup(int screenW, int screenH, int cx, int cy)
    {
        _spriteBatch.Draw(pixelTexture, new Rectangle(0, 0, screenW, screenH), Color.Black * 0.55f);

        int boxW = 460;
        int boxH = 246;
        int boxX = cx - boxW / 2;
        int boxY = cy - boxH / 2;

        _spriteBatch.Draw(pixelTexture, new Rectangle(boxX - 3, boxY - 3, boxW + 6, boxH + 6), Color.Gold);
        _spriteBatch.Draw(pixelTexture, new Rectangle(boxX, boxY, boxW, boxH), new Color(18, 22, 28) * 0.96f);
        _spriteBatch.Draw(pixelTexture, new Rectangle(boxX, boxY, boxW, 48), new Color(36, 92, 48));

        DrawCenteredBitmapText("MISSION COMPLETE", cx, boxY + 14, 3, Color.White);
        DrawCenteredBitmapText($"SECTOR {missionNumber} CLEARED", cx, boxY + 66, 2, Color.LightGreen);
        DrawCenteredBitmapText($"HOSTILES ELIMINATED: {enemiesKilled}/{totalMissionEnemies}", cx, boxY + 94, 2, Color.White);
        DrawCenteredBitmapText($"CLEAR TIME: {missionTimer:0.0}S | SCORE: {totalScore}", cx, boxY + 120, 2, Color.Silver);

        int btnW = 280;
        int btnH = 40;
        nextMissionButtonRect = new Rectangle(cx - btnW / 2, boxY + 174, btnW, btnH);
        bool hovering = nextMissionButtonRect.Contains(Mouse.GetState().Position);

        _spriteBatch.Draw(pixelTexture, nextMissionButtonRect, hovering ? Color.LimeGreen : new Color(46, 130, 62));
        DrawCenteredBitmapText("NEXT MISSION [ENTER]", cx, nextMissionButtonRect.Y + 13, 2, Color.White);
    }

    private void DrawCenteredBitmapText(string text, int centerX, int y, int scale, Color color)
    {
        int width = text.Length * 6 * scale - scale;
        DrawBitmapText(text, centerX - width / 2, y, scale, color);
    }

    private void DrawBitmapText(string text, int startX, int startY, int scale, Color color)
    {
        int cursorX = startX;
        foreach (char rawChar in text.ToUpperInvariant())
        {
            if (Font5x7.TryGetValue(rawChar, out string[] glyph))
            {
                for (int row = 0; row < 7; row++)
                {
                    for (int col = 0; col < 5; col++)
                    {
                        if (glyph[row][col] == '#')
                        {
                            _spriteBatch.Draw(
                                pixelTexture,
                                new Rectangle(cursorX + col * scale, startY + row * scale, scale, scale),
                                color
                            );
                        }
                    }
                }
            }
            cursorX += 6 * scale;
        }
    }
}