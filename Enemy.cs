using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;

namespace Battleground3D;

public struct VertexPositionNormalColor : IVertexType
{
    public Vector3 Position;
    public Vector3 Normal;
    public Color Color;

    public static readonly VertexDeclaration VertexDeclaration = new VertexDeclaration(
        new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
        new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.Normal, 0),
        new VertexElement(24, VertexElementFormat.Color, VertexElementUsage.Color, 0)
    );

    VertexDeclaration IVertexType.VertexDeclaration => VertexDeclaration;

    public VertexPositionNormalColor(Vector3 position, Vector3 normal, Color color)
    {
        Position = position;
        Normal = normal;
        Color = color;
    }
}

public class Enemy
{
    public Vector3 Position { get; private set; }
    public BoundingSphere Hitbox { get; private set; }
    public int Health { get; set; } = 3;
    public int MaxHealth { get; } = 3;

    private float speed;
    private float shootInterval;
    private float shootCooldown = 0.8f;
    private Vector3 facingDirection = Vector3.Forward;
    private float walkTimer = 0f;
    private bool isMoving = false;
    private float strafeSign = 1f;

    private static readonly Matrix[] IdentityBones = CreateIdentityBones();

    private static VertexBuffer upperBodyBuffer;
    private static int upperBodyPrimitives;
    private static VertexBuffer legBuffer;
    private static int legPrimitives;
    private static VertexBuffer rifleBuffer;
    private static int riflePrimitives;
    private static VertexBuffer unitBoxBuffer;
    private static int unitBoxPrimitives;
    private static BasicEffect soldierEffect;
    private static Texture2D fallbackWhiteTexture;

    private static Matrix[] CreateIdentityBones()
    {
        Matrix[] bones = new Matrix[SkinnedEffect.MaxBones];
        for (int i = 0; i < bones.Length; i++) bones[i] = Matrix.Identity;
        return bones;
    }

    public Enemy(Vector3 startPosition, int missionLevel = 1, int index = 0)
    {
        Position = startPosition;
        speed = 32f + Math.Min(missionLevel * 3f, 18f);
        shootInterval = Math.Max(0.85f, 1.55f - (missionLevel - 1) * 0.15f);
        strafeSign = (index % 2 == 0) ? 1f : -1f;
        Hitbox = new BoundingSphere(Position + new Vector3(0, 3.2f, 0), 3.4f);
    }

    public void Update(GameTime gameTime, Vector3 playerFeetPosition, Terrain terrain, List<Bullet> bullets, List<WorldCollider> obstacles)
    {
        Vector3 toPlayer = playerFeetPosition - Position;
        float distanceToPlayer = toPlayer.Length();
        toPlayer.Y = 0;

        if (toPlayer.LengthSquared() > 0.001f)
        {
            toPlayer.Normalize();
            facingDirection = toPlayer;
        }

        float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;

        if (distanceToPlayer > 95f)
        {
            Vector3 candidate = Position + toPlayer * speed * deltaTime;

            if (HitsObstacle(candidate, obstacles))
            {
                Vector3 sideDir = new Vector3(-toPlayer.Z * strafeSign, 0f, toPlayer.X * strafeSign);
                Vector3 sideCandidate = Position + sideDir * speed * deltaTime;
                if (!HitsObstacle(sideCandidate, obstacles))
                {
                    candidate = sideCandidate;
                }
                else
                {
                    strafeSign *= -1f;
                    candidate = Position;
                }
            }

            candidate.X = MathHelper.Clamp(candidate.X, -Camera.MapLimit, Camera.MapLimit);
            candidate.Z = MathHelper.Clamp(candidate.Z, -Camera.MapLimit, Camera.MapLimit);

            isMoving = Vector3.DistanceSquared(Position, candidate) > 0.0001f;
            Position = candidate;
            if (isMoving) walkTimer += deltaTime * 10f;
        }
        else
        {
            isMoving = false;
            walkTimer = 0f;
            shootCooldown -= deltaTime;
            if (shootCooldown <= 0f)
            {
                Vector3 chestPos = Position + new Vector3(0, 4.4f, 0);
                Vector3 targetChest = playerFeetPosition + new Vector3(0, 4.5f, 0);
                Vector3 aimDir = targetChest - chestPos;
                if (aimDir.LengthSquared() > 0) aimDir.Normalize();

                bullets.Add(new Bullet
                {
                    Position = chestPos + (aimDir * 2.5f),
                    Velocity = aimDir * 310f,
                    IsEnemy = true,
                    LifeTime = 2.5f
                });
                shootCooldown = shootInterval;
            }
        }

        float groundHeight = terrain.GetHeightAt(Position.X, Position.Z);
        Position = new Vector3(Position.X, groundHeight, Position.Z);
        Hitbox = new BoundingSphere(Position + new Vector3(0, 3.2f, 0), 3.4f);
    }

    private static bool HitsObstacle(Vector3 feetPos, List<WorldCollider> obstacles)
    {
        BoundingBox enemyBox = new BoundingBox(
            new Vector3(feetPos.X - 2.2f, feetPos.Y + 0.5f, feetPos.Z - 2.2f),
            new Vector3(feetPos.X + 2.2f, feetPos.Y + 6.0f, feetPos.Z + 2.2f)
        );

        foreach (WorldCollider obs in obstacles)
        {
            if (enemyBox.Intersects(obs.Bounds))
                return true;
        }
        return false;
    }

    public void Draw(GraphicsDevice device, Model humanModel, Model gunModel, bool hasHumanModel, bool hasGunModel, float humanScale, float humanYOffset, float gunScale, Matrix view, Matrix projection)
    {
        float rotation = (float)Math.Atan2(facingDirection.X, facingDirection.Z);
        float legSwing = isMoving ? (float)Math.Sin(walkTimer) * 0.55f : 0f;

        DrawCharacterAndGun(
            device,
            humanModel,
            gunModel,
            hasHumanModel,
            hasGunModel,
            humanScale,
            humanYOffset,
            gunScale,
            Position,
            rotation,
            facingDirection,
            legSwing,
            false,
            view,
            projection
        );
    }

    public static void DrawObstacles(GraphicsDevice device, List<WorldCollider> obstacles, Matrix view, Matrix projection)
    {
        EnsureBuiltInMeshes(device);
        soldierEffect.View = view;
        soldierEffect.Projection = projection;
        soldierEffect.FogEnabled = true;
        soldierEffect.FogColor = Color.SkyBlue.ToVector3();
        soldierEffect.FogStart = 180f;
        soldierEffect.FogEnd = 650f;

        foreach (WorldCollider obs in obstacles)
        {
            if (obs.Type == ObstacleType.Landmark) continue;

            soldierEffect.DiffuseColor = obs.PrimaryColor.ToVector3();
            soldierEffect.World = Matrix.CreateScale(obs.Size) * Matrix.CreateTranslation(obs.Position);
            DrawBuffer(device, unitBoxBuffer, unitBoxPrimitives);

            if (obs.Type == ObstacleType.ShippingContainer || obs.Type == ObstacleType.SandbagBunker)
            {
                soldierEffect.DiffuseColor = (obs.PrimaryColor * 0.72f).ToVector3();
                Vector3 trimSize = new Vector3(obs.Size.X * 1.01f, obs.Size.Y * 0.14f, obs.Size.Z * 1.01f);
                Vector3 trimPos = obs.Position + new Vector3(0f, obs.Size.Y * 0.43f, 0f);
                soldierEffect.World = Matrix.CreateScale(trimSize) * Matrix.CreateTranslation(trimPos);
                DrawBuffer(device, unitBoxBuffer, unitBoxPrimitives);
            }
        }
    }

    public static void DrawCharacterAndGun(
        GraphicsDevice device,
        Model humanModel,
        Model gunModel,
        bool hasHumanModel,
        bool hasGunModel,
        float humanScale,
        float humanYOffset,
        float gunScale,
        Vector3 feetPosition,
        float rotationY,
        Vector3 forwardDir,
        float legSwingAngle,
        bool isPlayer,
        Matrix view,
        Matrix projection)
    {
        EnsureBuiltInMeshes(device);

        // 1. Draw Character (External Mixamo/FBX Model if compiled, otherwise Smooth Anatomical 3D Soldier)
        if (hasHumanModel && humanModel != null)
        {
            Matrix[] humanBones = new Matrix[humanModel.Bones.Count];
            humanModel.CopyAbsoluteBoneTransformsTo(humanBones);

            foreach (ModelMesh mesh in humanModel.Meshes)
            {
                Matrix world = humanBones[mesh.ParentBone.Index]
                             * Matrix.CreateScale(humanScale)
                             * Matrix.CreateRotationY(rotationY)
                             * Matrix.CreateTranslation(feetPosition + new Vector3(0, humanYOffset, 0));

                foreach (Effect effect in mesh.Effects)
                {
                    if (effect is SkinnedEffect skinned)
                    {
                        skinned.SetBoneTransforms(IdentityBones);
                        if (skinned.Texture == null)
                        {
                            skinned.Texture = fallbackWhiteTexture;
                            skinned.DiffuseColor = isPlayer ? Color.SteelBlue.ToVector3() : Color.DarkOliveGreen.ToVector3();
                        }
                    }
                    if (effect is IEffectMatrices matrices)
                    {
                        matrices.World = world;
                        matrices.View = view;
                        matrices.Projection = projection;
                    }
                    if (effect is IEffectLights lights) lights.EnableDefaultLighting();
                    if (effect is IEffectFog fog)
                    {
                        fog.FogEnabled = true;
                        fog.FogColor = Color.SkyBlue.ToVector3();
                        fog.FogStart = 180f;
                        fog.FogEnd = 650f;
                    }
                }
                mesh.Draw();
            }
        }
        else
        {
            Matrix rootTransform = Matrix.CreateRotationY(rotationY) * Matrix.CreateTranslation(feetPosition);
            soldierEffect.View = view;
            soldierEffect.Projection = projection;
            soldierEffect.DiffuseColor = isPlayer ? new Vector3(0.84f, 0.92f, 1.0f) : new Vector3(1.0f, 0.86f, 0.84f);

            // Smooth Sculpted Torso, Helmet, Visor & Arms
            soldierEffect.World = rootTransform;
            DrawBuffer(device, upperBodyBuffer, upperBodyPrimitives);

            // Left Leg (pivots naturally at hip Y = 3.05f)
            Matrix leftHip = Matrix.CreateRotationX(legSwingAngle) * Matrix.CreateTranslation(-0.42f, 3.05f, 0f) * rootTransform;
            soldierEffect.World = leftHip;
            DrawBuffer(device, legBuffer, legPrimitives);

            // Right Leg
            Matrix rightHip = Matrix.CreateRotationX(-legSwingAngle) * Matrix.CreateTranslation(0.42f, 3.05f, 0f) * rootTransform;
            soldierEffect.World = rightHip;
            DrawBuffer(device, legBuffer, legPrimitives);
        }

        // 2. Draw Weapon in Right Hand
        Vector3 rightHandOffset = Vector3.Cross(forwardDir, Vector3.Up) * 0.68f;
        Vector3 gunPos = feetPosition + new Vector3(0, 4.35f, 0) + (forwardDir * 1.15f) + rightHandOffset;

        if (hasGunModel && gunModel != null)
        {
            Matrix[] gunBones = new Matrix[gunModel.Bones.Count];
            gunModel.CopyAbsoluteBoneTransformsTo(gunBones);

            foreach (ModelMesh mesh in gunModel.Meshes)
            {
                Matrix world = gunBones[mesh.ParentBone.Index]
                             * Matrix.CreateScale(gunScale)
                             * Matrix.CreateRotationY(rotationY)
                             * Matrix.CreateTranslation(gunPos);

                foreach (Effect effect in mesh.Effects)
                {
                    if (effect is IEffectMatrices matrices)
                    {
                        matrices.World = world;
                        matrices.View = view;
                        matrices.Projection = projection;
                    }
                    if (effect is IEffectLights lights) lights.EnableDefaultLighting();
                }
                mesh.Draw();
            }
        }
        else
        {
            soldierEffect.View = view;
            soldierEffect.Projection = projection;
            soldierEffect.DiffuseColor = Vector3.One;
            soldierEffect.World = Matrix.CreateScale(1.12f) * Matrix.CreateRotationY(rotationY) * Matrix.CreateTranslation(gunPos);
            DrawBuffer(device, rifleBuffer, riflePrimitives);
        }
    }

    public static void DrawFirstPersonRifle(GraphicsDevice device, Matrix localWorld, Matrix view, Matrix projection)
    {
        EnsureBuiltInMeshes(device);
        soldierEffect.World = localWorld;
        soldierEffect.View = view;
        soldierEffect.Projection = projection;
        soldierEffect.DiffuseColor = Vector3.One;
        soldierEffect.FogEnabled = false;

        DrawBuffer(device, rifleBuffer, riflePrimitives);

        soldierEffect.FogEnabled = true;
    }

    private static void DrawBuffer(GraphicsDevice device, VertexBuffer buffer, int primitiveCount)
    {
        device.SetVertexBuffer(buffer);
        foreach (EffectPass pass in soldierEffect.CurrentTechnique.Passes)
        {
            pass.Apply();
            device.DrawPrimitives(PrimitiveType.TriangleList, 0, primitiveCount);
        }
    }

    private static void EnsureBuiltInMeshes(GraphicsDevice device)
    {
        if (soldierEffect != null) return;

        fallbackWhiteTexture = new Texture2D(device, 1, 1);
        fallbackWhiteTexture.SetData(new[] { Color.White });

        soldierEffect = new BasicEffect(device)
        {
            VertexColorEnabled = true,
            FogEnabled = true,
            FogColor = Color.SkyBlue.ToVector3(),
            FogStart = 180f,
            FogEnd = 650f
        };
        soldierEffect.EnableDefaultLighting();

        // 1. Smooth-Shaded Anatomical Tactical Soldier Upper Body
        var bodyVerts = new List<VertexPositionNormalColor>();
        Color vest = new Color(66, 80, 56);
        Color vestTrim = new Color(46, 54, 42);
        Color uniform = new Color(84, 94, 74);
        Color gear = new Color(36, 40, 38);
        Color skin = new Color(206, 164, 134);
        Color helmet = new Color(48, 56, 44);
        Color visor = new Color(18, 28, 42);

        // Pelvis & Tactical Belt (smooth tapered cylinders)
        AddTaperedLimb(bodyVerts, new Vector3(0f, 2.85f, 0f), new Vector3(0f, 3.30f, 0f), 0.72f, 0.76f, 1.35f, 0.85f, 16, gear);

        // Muscular Torso & Plate Carrier Vest (elliptical smooth cylinder)
        AddTaperedLimb(bodyVerts, new Vector3(0f, 3.28f, 0f), new Vector3(0f, 4.92f, 0f), 0.74f, 0.92f, 1.32f, 0.84f, 18, vest);
        // Chest Armor Plate & Shoulder Straps
        AddTaperedLimb(bodyVerts, new Vector3(0f, 3.65f, 0.14f), new Vector3(0f, 4.75f, 0.12f), 0.62f, 0.68f, 1.15f, 0.68f, 14, vestTrim);
        // Tactical Backpack
        AddTaperedLimb(bodyVerts, new Vector3(0f, 3.55f, -0.45f), new Vector3(0f, 4.75f, -0.42f), 0.56f, 0.50f, 1.10f, 0.55f, 14, gear);

        // Neck & Smooth Ellipsoid Human Head + Jaw
        AddTaperedLimb(bodyVerts, new Vector3(0f, 4.88f, 0f), new Vector3(0f, 5.26f, 0.02f), 0.30f, 0.27f, 1.0f, 1.0f, 14, skin);
        AddSphere(bodyVerts, new Vector3(0f, 5.72f, 0.04f), new Vector3(0.46f, 0.54f, 0.50f), 16, 10, skin);

        // Contoured Combat Helmet Dome & Tactical Visor
        AddHemisphere(bodyVerts, new Vector3(0f, 5.76f, -0.02f), new Vector3(0.54f, 0.56f, 0.58f), 16, 8, helmet);
        AddTaperedLimb(bodyVerts, new Vector3(0f, 5.66f, 0.14f), new Vector3(0f, 5.88f, 0.14f), 0.44f, 0.46f, 1.05f, 0.96f, 14, visor);

        // Rounded Shoulder Pauldrons
        AddSphere(bodyVerts, new Vector3(0.95f, 4.72f, 0f), new Vector3(0.34f, 0.32f, 0.34f), 12, 8, uniform);
        AddSphere(bodyVerts, new Vector3(-0.95f, 4.72f, 0f), new Vector3(0.34f, 0.32f, 0.34f), 12, 8, uniform);

        // Right Arm (Upper arm -> Elbow -> Forearm -> Gloved Hand gripping trigger)
        AddTaperedLimb(bodyVerts, new Vector3(0.96f, 4.68f, 0.02f), new Vector3(0.90f, 4.22f, 0.38f), 0.24f, 0.20f, 1.0f, 1.0f, 12, uniform);
        AddTaperedLimb(bodyVerts, new Vector3(0.90f, 4.22f, 0.38f), new Vector3(0.72f, 4.32f, 0.92f), 0.20f, 0.16f, 1.0f, 1.0f, 12, skin);
        AddSphere(bodyVerts, new Vector3(0.70f, 4.33f, 0.98f), new Vector3(0.18f, 0.16f, 0.22f), 10, 6, gear);

        // Left Arm (Upper arm -> Elbow -> Forearm -> Gloved Hand supporting barrel)
        AddTaperedLimb(bodyVerts, new Vector3(-0.96f, 4.68f, 0.02f), new Vector3(-0.82f, 4.18f, 0.55f), 0.24f, 0.20f, 1.0f, 1.0f, 12, uniform);
        AddTaperedLimb(bodyVerts, new Vector3(-0.82f, 4.18f, 0.55f), new Vector3(0.28f, 4.30f, 1.42f), 0.20f, 0.16f, 1.0f, 1.0f, 12, skin);
        AddSphere(bodyVerts, new Vector3(0.34f, 4.30f, 1.48f), new Vector3(0.18f, 0.16f, 0.22f), 10, 6, gear);

        upperBodyPrimitives = bodyVerts.Count / 3;
        upperBodyBuffer = new VertexBuffer(device, typeof(VertexPositionNormalColor), bodyVerts.Count, BufferUsage.WriteOnly);
        upperBodyBuffer.SetData(bodyVerts.ToArray());

        // 2. Smooth-Shaded Articulated Human Leg (Hip Y=0 -> Knee Y=-1.35 -> Ankle Y=-2.65 -> Boot)
        var legVerts = new List<VertexPositionNormalColor>();
        Color pants = new Color(62, 70, 56);
        Color kneePad = new Color(34, 36, 38);
        Color boot = new Color(26, 28, 30);

        AddSphere(legVerts, new Vector3(0f, -0.05f, 0f), new Vector3(0.34f, 0.30f, 0.34f), 12, 6, pants);
        AddTaperedLimb(legVerts, new Vector3(0f, 0f, 0f), new Vector3(0f, -1.35f, 0.03f), 0.34f, 0.25f, 1.0f, 1.05f, 14, pants);
        AddSphere(legVerts, new Vector3(0f, -1.35f, 0.14f), new Vector3(0.22f, 0.20f, 0.16f), 10, 6, kneePad);
        AddTaperedLimb(legVerts, new Vector3(0f, -1.35f, 0.03f), new Vector3(0f, -2.58f, -0.02f), 0.25f, 0.19f, 1.0f, 1.02f, 14, pants);
        AddTaperedLimb(legVerts, new Vector3(0f, -2.58f, 0.04f), new Vector3(0f, -3.02f, 0.14f), 0.22f, 0.25f, 1.0f, 1.55f, 14, boot);

        legPrimitives = legVerts.Count / 3;
        legBuffer = new VertexBuffer(device, typeof(VertexPositionNormalColor), legVerts.Count, BufferUsage.WriteOnly);
        legBuffer.SetData(legVerts.ToArray());

        // 3. Detailed Tactical M4A1 Carbine (Smooth cylindrical barrel, suppressor, optic & stock)
        var gunVerts = new List<VertexPositionNormalColor>();
        Color polymer = new Color(34, 36, 40);
        Color receiver = new Color(58, 62, 68);
        Color barrelMetal = new Color(24, 26, 30);
        Color opticLens = new Color(40, 195, 235);

        AddBox(gunVerts, new Vector3(0f, 0.04f, -0.72f), new Vector3(0.15f, 0.25f, 0.72f), polymer);
        AddBox(gunVerts, new Vector3(0f, 0.10f, 0.02f), new Vector3(0.19f, 0.28f, 0.92f), receiver);
        AddBox(gunVerts, new Vector3(0f, -0.20f, -0.22f), new Vector3(0.14f, 0.32f, 0.18f), polymer);
        AddBox(gunVerts, new Vector3(0f, -0.30f, 0.22f), new Vector3(0.13f, 0.48f, 0.22f), barrelMetal);
        // Smooth cylindrical handguard, barrel & suppressor
        AddTaperedLimb(gunVerts, new Vector3(0f, 0.12f, 0.46f), new Vector3(0f, 0.12f, 1.12f), 0.11f, 0.10f, 1.0f, 1.15f, 12, receiver);
        AddTaperedLimb(gunVerts, new Vector3(0f, 0.13f, 1.12f), new Vector3(0f, 0.13f, 1.72f), 0.045f, 0.045f, 1.0f, 1.0f, 12, barrelMetal);
        AddTaperedLimb(gunVerts, new Vector3(0f, 0.13f, 1.54f), new Vector3(0f, 0.13f, 1.82f), 0.07f, 0.07f, 1.0f, 1.0f, 12, polymer);
        // Holographic Optic
        AddBox(gunVerts, new Vector3(0f, 0.31f, 0.05f), new Vector3(0.15f, 0.15f, 0.30f), polymer);
        AddBox(gunVerts, new Vector3(0f, 0.31f, 0.21f), new Vector3(0.11f, 0.10f, 0.03f), opticLens);

        riflePrimitives = gunVerts.Count / 3;
        rifleBuffer = new VertexBuffer(device, typeof(VertexPositionNormalColor), gunVerts.Count, BufferUsage.WriteOnly);
        rifleBuffer.SetData(gunVerts.ToArray());

        // 4. Unit 1x1x1 Cube for Tactical Cover & Obstacles
        var boxVerts = new List<VertexPositionNormalColor>();
        AddBox(boxVerts, Vector3.Zero, Vector3.One, Color.White);
        unitBoxPrimitives = boxVerts.Count / 3;
        unitBoxBuffer = new VertexBuffer(device, typeof(VertexPositionNormalColor), boxVerts.Count, BufferUsage.WriteOnly);
        unitBoxBuffer.SetData(boxVerts.ToArray());
    }

    // Smooth-shaded tapered cylinder/limb along any 3D axis (supports elliptical cross-sections)
    private static void AddTaperedLimb(
        List<VertexPositionNormalColor> verts,
        Vector3 start,
        Vector3 end,
        float rStart,
        float rEnd,
        float scaleX,
        float scaleZ,
        int segments,
        Color color)
    {
        Vector3 axis = end - start;
        float len = axis.Length();
        if (len < 0.0001f) return;

        Vector3 up = axis / len;
        Vector3 refVec = Math.Abs(up.Y) < 0.95f ? Vector3.Up : Vector3.Forward;
        Vector3 right = Vector3.Normalize(Vector3.Cross(refVec, up));
        Vector3 forward = Vector3.Cross(up, right);

        for (int i = 0; i < segments; i++)
        {
            float a0 = MathHelper.TwoPi * i / segments;
            float a1 = MathHelper.TwoPi * (i + 1) / segments;

            float c0 = (float)Math.Cos(a0), s0 = (float)Math.Sin(a0);
            float c1 = (float)Math.Cos(a1), s1 = (float)Math.Sin(a1);

            Vector3 dir0 = right * (c0 * scaleX) + forward * (s0 * scaleZ);
            Vector3 dir1 = right * (c1 * scaleX) + forward * (s1 * scaleZ);

            Vector3 p00 = start + dir0 * rStart;
            Vector3 p10 = start + dir1 * rStart;
            Vector3 p01 = end + dir0 * rEnd;
            Vector3 p11 = end + dir1 * rEnd;

            Vector3 n0 = Vector3.Normalize(dir0);
            Vector3 n1 = Vector3.Normalize(dir1);

            verts.Add(new VertexPositionNormalColor(p00, n0, color));
            verts.Add(new VertexPositionNormalColor(p10, n1, color));
            verts.Add(new VertexPositionNormalColor(p11, n1, color));

            verts.Add(new VertexPositionNormalColor(p00, n0, color));
            verts.Add(new VertexPositionNormalColor(p11, n1, color));
            verts.Add(new VertexPositionNormalColor(p01, n0, color));

            // End caps
            verts.Add(new VertexPositionNormalColor(start, -up, color));
            verts.Add(new VertexPositionNormalColor(p10, -up, color));
            verts.Add(new VertexPositionNormalColor(p00, -up, color));

            verts.Add(new VertexPositionNormalColor(end, up, color));
            verts.Add(new VertexPositionNormalColor(p01, up, color));
            verts.Add(new VertexPositionNormalColor(p11, up, color));
        }
    }

    // Smooth-shaded ellipsoid/sphere for head, shoulders, knees & hands
    private static void AddSphere(List<VertexPositionNormalColor> verts, Vector3 center, Vector3 radii, int slices, int stacks, Color color)
    {
        for (int st = 0; st < stacks; st++)
        {
            float phi0 = MathHelper.Pi * st / stacks;
            float phi1 = MathHelper.Pi * (st + 1) / stacks;

            float y0 = (float)Math.Cos(phi0), r0 = (float)Math.Sin(phi0);
            float y1 = (float)Math.Cos(phi1), r1 = (float)Math.Sin(phi1);

            for (int sl = 0; sl < slices; sl++)
            {
                float th0 = MathHelper.TwoPi * sl / slices;
                float th1 = MathHelper.TwoPi * (sl + 1) / slices;

                Vector3 u00 = new((float)Math.Cos(th0) * r0, y0, (float)Math.Sin(th0) * r0);
                Vector3 u10 = new((float)Math.Cos(th1) * r0, y0, (float)Math.Sin(th1) * r0);
                Vector3 u01 = new((float)Math.Cos(th0) * r1, y1, (float)Math.Sin(th0) * r1);
                Vector3 u11 = new((float)Math.Cos(th1) * r1, y1, (float)Math.Sin(th1) * r1);

                verts.Add(new VertexPositionNormalColor(center + u00 * radii, Vector3.Normalize(u00), color));
                verts.Add(new VertexPositionNormalColor(center + u10 * radii, Vector3.Normalize(u10), color));
                verts.Add(new VertexPositionNormalColor(center + u11 * radii, Vector3.Normalize(u11), color));

                verts.Add(new VertexPositionNormalColor(center + u00 * radii, Vector3.Normalize(u00), color));
                verts.Add(new VertexPositionNormalColor(center + u11 * radii, Vector3.Normalize(u11), color));
                verts.Add(new VertexPositionNormalColor(center + u01 * radii, Vector3.Normalize(u01), color));
            }
        }
    }

    // Smooth-shaded upper dome for combat helmet
    private static void AddHemisphere(List<VertexPositionNormalColor> verts, Vector3 center, Vector3 radii, int slices, int stacks, Color color)
    {
        for (int st = 0; st < stacks; st++)
        {
            float phi0 = MathHelper.PiOver2 * st / stacks;
            float phi1 = MathHelper.PiOver2 * (st + 1) / stacks;

            float y0 = (float)Math.Cos(phi0), r0 = (float)Math.Sin(phi0);
            float y1 = (float)Math.Cos(phi1), r1 = (float)Math.Sin(phi1);

            for (int sl = 0; sl < slices; sl++)
            {
                float th0 = MathHelper.TwoPi * sl / slices;
                float th1 = MathHelper.TwoPi * (sl + 1) / slices;

                Vector3 u00 = new((float)Math.Cos(th0) * r0, y0, (float)Math.Sin(th0) * r0);
                Vector3 u10 = new((float)Math.Cos(th1) * r0, y0, (float)Math.Sin(th1) * r0);
                Vector3 u01 = new((float)Math.Cos(th0) * r1, y1, (float)Math.Sin(th0) * r1);
                Vector3 u11 = new((float)Math.Cos(th1) * r1, y1, (float)Math.Sin(th1) * r1);

                verts.Add(new VertexPositionNormalColor(center + u00 * radii, Vector3.Normalize(u00), color));
                verts.Add(new VertexPositionNormalColor(center + u10 * radii, Vector3.Normalize(u10), color));
                verts.Add(new VertexPositionNormalColor(center + u11 * radii, Vector3.Normalize(u11), color));

                verts.Add(new VertexPositionNormalColor(center + u00 * radii, Vector3.Normalize(u00), color));
                verts.Add(new VertexPositionNormalColor(center + u11 * radii, Vector3.Normalize(u11), color));
                verts.Add(new VertexPositionNormalColor(center + u01 * radii, Vector3.Normalize(u01), color));
            }
        }
    }

    private static void AddBox(List<VertexPositionNormalColor> verts, Vector3 center, Vector3 size, Color color)
    {
        Vector3 h = size * 0.5f;
        Vector3 p000 = center + new Vector3(-h.X, -h.Y, -h.Z);
        Vector3 p001 = center + new Vector3(-h.X, -h.Y,  h.Z);
        Vector3 p010 = center + new Vector3(-h.X,  h.Y, -h.Z);
        Vector3 p011 = center + new Vector3(-h.X,  h.Y,  h.Z);
        Vector3 p100 = center + new Vector3( h.X, -h.Y, -h.Z);
        Vector3 p101 = center + new Vector3( h.X, -h.Y,  h.Z);
        Vector3 p110 = center + new Vector3( h.X,  h.Y, -h.Z);
        Vector3 p111 = center + new Vector3( h.X,  h.Y,  h.Z);

        AddQuad(verts, p001, p101, p111, p011, Vector3.Backward, color);
        AddQuad(verts, p100, p000, p010, p110, Vector3.Forward, color);
        AddQuad(verts, p000, p001, p011, p010, Vector3.Left, color);
        AddQuad(verts, p101, p100, p110, p111, Vector3.Right, color);
        AddQuad(verts, p011, p111, p110, p010, Vector3.Up, color);
        AddQuad(verts, p000, p100, p101, p001, Vector3.Down, color);
    }

    private static void AddQuad(List<VertexPositionNormalColor> verts, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Color color)
    {
        verts.Add(new VertexPositionNormalColor(a, normal, color));
        verts.Add(new VertexPositionNormalColor(b, normal, color));
        verts.Add(new VertexPositionNormalColor(c, normal, color));

        verts.Add(new VertexPositionNormalColor(a, normal, color));
        verts.Add(new VertexPositionNormalColor(c, normal, color));
        verts.Add(new VertexPositionNormalColor(d, normal, color));
    }
}