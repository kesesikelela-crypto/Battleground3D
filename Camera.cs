using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using System.Collections.Generic;

namespace Battleground3D;

public enum ObstacleType
{
    Landmark,
    ShippingContainer,
    ConcreteBarrier,
    SandbagBunker,
    SupplyCrate,
    PerimeterWall
}

public class WorldCollider
{
    public BoundingBox Bounds;
    public ObstacleType Type;
    public Vector3 Position;
    public Vector3 Size;
    public Color PrimaryColor;
}

public class Camera
{
    public Matrix View { get; private set; }
    public Matrix Projection { get; private set; }

    public Vector3 Position { get; set; }
    public Vector3 PlayerPosition { get; set; }
    public Vector3 Forward { get; private set; }
    public Vector3 AimDirection { get; private set; }
    public float Yaw { get; private set; }

    public bool IsMouseLocked { get; private set; } = false;
    public bool IsSprinting { get; private set; } = false;
    public bool IsAiming { get; private set; } = false;
    public float AimLerp { get; private set; } = 0f;
    public bool IsThirdPerson { get; set; } = false;

    public Vector2 WeaponSway { get; private set; }
    public float RecoilOffset { get; private set; }

    private float pitch;
    private float menuOrbitAngle = 0.4f;
    private GraphicsDevice graphics;
    private Terrain terrain;
    private MouseState prevMouse;
    private KeyboardState prevKeyboard;

    private Vector3 horizontalVelocity = Vector3.Zero;
    private float verticalVelocity = 0f;
    private bool isGrounded = false;
    private float bobTimer = 0f;
    private float currentFov = MathHelper.ToRadians(55f);

    public const float MapLimit = 215f;
    private const float PlayerRadius = 2.4f;
    private const float PlayerHeight = 6.2f;

    public Camera(GraphicsDevice graphicsDevice, Terrain terrainMap)
    {
        graphics = graphicsDevice;
        terrain = terrainMap;
        PlayerPosition = new Vector3(0, 40, 165);
        Position = PlayerPosition + new Vector3(0, 6f, 0);
        Projection = Matrix.CreatePerspectiveFieldOfView(currentFov, graphicsDevice.Viewport.AspectRatio, 0.2f, 1200f);
    }

    public void ForceUnlockMouse()
    {
        IsMouseLocked = false;
        IsAiming = false;
    }

    public void Respawn(Vector3 spawnPoint)
    {
        PlayerPosition = spawnPoint;
        Yaw = 0f;
        pitch = 0f;
        IsAiming = false;
        AimLerp = 0f;
        horizontalVelocity = Vector3.Zero;
        verticalVelocity = 0f;
        UpdateCameraMatrices(0f, null);
    }

    public void TriggerRecoil()
    {
        RecoilOffset = IsAiming ? 0.13f : 0.22f;
        float kick = IsAiming ? 0.009f : 0.014f;
        pitch = MathHelper.Clamp(pitch + kick, -1.4f, 1.4f);
    }

    public void UpdateMenuOrbit(GameTime gameTime)
    {
        IsMouseLocked = false;
        IsSprinting = false;
        IsAiming = false;
        AimLerp = 0f;
        float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
        menuOrbitAngle += deltaTime * 0.14f;

        float radius = 155f;
        float camX = (float)Math.Cos(menuOrbitAngle) * radius;
        float camZ = (float)Math.Sin(menuOrbitAngle) * radius;
        float camY = terrain.GetHeightAt(camX, camZ) + 46f;

        Position = new Vector3(camX, camY, camZ);
        Vector3 lookTarget = new Vector3(0f, terrain.GetHeightAt(0f, -20f) + 12f, -20f);
        Forward = Vector3.Normalize(lookTarget - Position);
        AimDirection = Forward;
        View = Matrix.CreateLookAt(Position, lookTarget, Vector3.Up);
    }

    public void Update(GameTime gameTime, bool isWindowActive, List<WorldCollider> obstacles, bool freezeControls)
    {
        var keyboard = Keyboard.GetState();
        var mouse = Mouse.GetState();
        float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;

        if (freezeControls)
        {
            IsMouseLocked = false;
            IsSprinting = false;
            IsAiming = false;
            AimLerp = 0f;
            prevMouse = mouse;
            prevKeyboard = keyboard;
            UpdateCameraMatrices(0f, obstacles);
            return;
        }

        // 1. Toggle First-Person / Third-Person View with 'V'
        if (isWindowActive && keyboard.IsKeyDown(Keys.V) && prevKeyboard.IsKeyUp(Keys.V))
        {
            IsThirdPerson = !IsThirdPerson;
        }

        // 2. Smart Focus: Left-Click locks aim, Alt unlocks cursor
        bool altPressed = (keyboard.IsKeyDown(Keys.LeftAlt) && prevKeyboard.IsKeyUp(Keys.LeftAlt))
                       || (keyboard.IsKeyDown(Keys.RightAlt) && prevKeyboard.IsKeyUp(Keys.RightAlt));

        if (!isWindowActive)
        {
            IsMouseLocked = false;
            IsAiming = false;
        }
        else
        {
            if (mouse.LeftButton == ButtonState.Pressed && prevMouse.LeftButton == ButtonState.Released && !IsMouseLocked)
            {
                IsMouseLocked = true;
                Mouse.SetPosition(graphics.Viewport.Width / 2, graphics.Viewport.Height / 2);
            }
            else if (altPressed && IsMouseLocked)
            {
                IsMouseLocked = false;
                IsAiming = false;
            }
        }

        // 3. Hold Right Mouse Button to Aim Down Sights (ADS)
        IsAiming = isWindowActive && IsMouseLocked && mouse.RightButton == ButtonState.Pressed;
        float targetAim = IsAiming ? 1f : 0f;
        AimLerp = MathHelper.Lerp(AimLerp, targetAim, MathHelper.Clamp(14f * deltaTime, 0f, 1f));

        // 4. Mouse Look (Precision sensitivity when aiming)
        if (isWindowActive && IsMouseLocked)
        {
            float deltaX = mouse.X - (graphics.Viewport.Width / 2f);
            float deltaY = mouse.Y - (graphics.Viewport.Height / 2f);
            float sensitivity = MathHelper.Lerp(0.004f, 0.0022f, AimLerp);

            Yaw -= deltaX * sensitivity;
            pitch -= deltaY * sensitivity;
            pitch = MathHelper.Clamp(pitch, -1.35f, 1.35f);

            Mouse.SetPosition(graphics.Viewport.Width / 2, graphics.Viewport.Height / 2);
        }

        prevMouse = mouse;
        prevKeyboard = keyboard;

        // 5. Walking Direction (Flat XZ Plane)
        Matrix yawRotation = Matrix.CreateRotationY(Yaw);
        Vector3 flatForward = Vector3.Transform(Vector3.Forward, yawRotation);
        Vector3 flatRight = Vector3.Transform(Vector3.Right, yawRotation);

        Vector3 inputDir = Vector3.Zero;
        IsSprinting = false;

        if (isWindowActive)
        {
            if (keyboard.IsKeyDown(Keys.W)) inputDir += flatForward;
            if (keyboard.IsKeyDown(Keys.S)) inputDir -= flatForward;
            if (keyboard.IsKeyDown(Keys.A)) inputDir -= flatRight;
            if (keyboard.IsKeyDown(Keys.D)) inputDir += flatRight;

            if (inputDir.LengthSquared() > 0)
            {
                inputDir.Normalize();
                if (!IsAiming && keyboard.IsKeyDown(Keys.LeftShift) && keyboard.IsKeyDown(Keys.W))
                {
                    IsSprinting = true;
                }
            }

            if (keyboard.IsKeyDown(Keys.Space) && isGrounded)
            {
                verticalVelocity = 25f;
                isGrounded = false;
            }
        }

        float targetSpeed = IsAiming ? 26f : (IsSprinting ? 78f : 45f);
        Vector3 targetVelocity = inputDir * targetSpeed;
        float accelRate = inputDir.LengthSquared() > 0 ? 12f : 16f;
        horizontalVelocity = Vector3.Lerp(horizontalVelocity, targetVelocity, MathHelper.Clamp(accelRate * deltaTime, 0f, 1f));

        // 6. Horizontal Movement with Axis-Separated Solid Landmark & Cover Collision
        Vector3 nextFeet = PlayerPosition;

        float tryX = MathHelper.Clamp(nextFeet.X + horizontalVelocity.X * deltaTime, -MapLimit, MapLimit);
        if (!CollidesHorizontally(new Vector3(tryX, nextFeet.Y, nextFeet.Z), obstacles))
        {
            nextFeet.X = tryX;
        }
        else
        {
            horizontalVelocity.X = 0f;
        }

        float tryZ = MathHelper.Clamp(nextFeet.Z + horizontalVelocity.Z * deltaTime, -MapLimit, MapLimit);
        if (!CollidesHorizontally(new Vector3(nextFeet.X, nextFeet.Y, tryZ), obstacles))
        {
            nextFeet.Z = tryZ;
        }
        else
        {
            horizontalVelocity.Z = 0f;
        }

        // 7. Gravity, Terrain Floor & Landing on Top of Low Cover
        verticalVelocity -= 56f * deltaTime;
        nextFeet.Y += verticalVelocity * deltaTime;

        float supportHeight = terrain.GetHeightAt(nextFeet.X, nextFeet.Z);
        foreach (WorldCollider obs in obstacles)
        {
            if (obs.Type == ObstacleType.Landmark || obs.Type == ObstacleType.PerimeterWall)
                continue;

            bool withinXZ = (nextFeet.X + PlayerRadius > obs.Bounds.Min.X) && (nextFeet.X - PlayerRadius < obs.Bounds.Max.X)
                         && (nextFeet.Z + PlayerRadius > obs.Bounds.Min.Z) && (nextFeet.Z - PlayerRadius < obs.Bounds.Max.Z);

            if (withinXZ && PlayerPosition.Y >= obs.Bounds.Max.Y - 0.8f)
            {
                supportHeight = Math.Max(supportHeight, obs.Bounds.Max.Y);
            }
        }

        if (nextFeet.Y <= supportHeight)
        {
            nextFeet.Y = supportHeight;
            verticalVelocity = 0f;
            isGrounded = true;
        }
        else
        {
            isGrounded = false;
        }

        PlayerPosition = nextFeet;

        // 8. Dynamic ADS / Sprint FOV & Weapon Sway
        float hipFov = IsSprinting ? MathHelper.ToRadians(62f) : MathHelper.ToRadians(55f);
        float adsFov = IsThirdPerson ? MathHelper.ToRadians(40f) : MathHelper.ToRadians(35f);
        float targetFov = MathHelper.Lerp(hipFov, adsFov, AimLerp);
        currentFov = MathHelper.Lerp(currentFov, targetFov, MathHelper.Clamp(12f * deltaTime, 0f, 1f));
        Projection = Matrix.CreatePerspectiveFieldOfView(currentFov, graphics.Viewport.AspectRatio, 0.2f, 1200f);

        float speedRatio = horizontalVelocity.Length() / 78f;
        float bobOffset = 0f;

        if (isGrounded && speedRatio > 0.05f)
        {
            float bobFrequency = IsSprinting ? 14f : 9.5f;
            float aimDamp = MathHelper.Lerp(1f, 0.22f, AimLerp);
            float bobAmplitude = (IsSprinting ? 0.28f : 0.13f) * aimDamp;
            bobTimer += deltaTime * bobFrequency;

            bobOffset = (float)Math.Sin(bobTimer) * bobAmplitude;
            WeaponSway = new Vector2(
                (float)Math.Cos(bobTimer * 0.5f) * (IsSprinting ? 0.10f : 0.04f) * aimDamp,
                (float)Math.Abs(Math.Sin(bobTimer * 0.5f)) * (IsSprinting ? 0.08f : 0.03f) * aimDamp
            );
        }
        else
        {
            bobTimer = 0f;
            WeaponSway = Vector2.Lerp(WeaponSway, Vector2.Zero, MathHelper.Clamp(10f * deltaTime, 0f, 1f));
        }

        RecoilOffset = MathHelper.Lerp(RecoilOffset, 0f, MathHelper.Clamp(14f * deltaTime, 0f, 1f));

        UpdateCameraMatrices(bobOffset, obstacles);
    }

    private bool CollidesHorizontally(Vector3 feetPos, List<WorldCollider> obstacles)
    {
        BoundingBox playerBox = new BoundingBox(
            new Vector3(feetPos.X - PlayerRadius, feetPos.Y + 0.5f, feetPos.Z - PlayerRadius),
            new Vector3(feetPos.X + PlayerRadius, feetPos.Y + PlayerHeight, feetPos.Z + PlayerRadius)
        );

        foreach (WorldCollider obs in obstacles)
        {
            if (playerBox.Intersects(obs.Bounds))
            {
                return true;
            }
        }
        return false;
    }

    private void UpdateCameraMatrices(float bobOffset, List<WorldCollider> obstacles)
    {
        Matrix fullRotation = Matrix.CreateFromYawPitchRoll(Yaw, pitch, 0);
        Forward = Vector3.Transform(Vector3.Forward, fullRotation);

        Matrix yawRotation = Matrix.CreateRotationY(Yaw);
        Vector3 flatRight = Vector3.Transform(Vector3.Right, yawRotation);

        if (!IsThirdPerson)
        {
            Position = PlayerPosition + new Vector3(0, 6.0f + bobOffset, 0);
            AimDirection = Forward;
            View = Matrix.CreateLookAt(Position, Position + Forward, Vector3.Up);
        }
        else
        {
            float shoulderRight = MathHelper.Lerp(2.1f, 2.35f, AimLerp);
            Vector3 shoulderPivot = PlayerPosition + new Vector3(0, 5.6f, 0) + (flatRight * shoulderRight);
            float camDist = MathHelper.Lerp(14f, 8.2f, AimLerp);

            if (obstacles != null)
            {
                Ray backRay = new Ray(shoulderPivot, -Forward);
                foreach (WorldCollider obs in obstacles)
                {
                    float? hit = backRay.Intersects(obs.Bounds);
                    if (hit.HasValue && hit.Value < camDist)
                    {
                        camDist = Math.Max(2.5f, hit.Value - 0.8f);
                    }
                }
            }

            Vector3 desiredCamPos = shoulderPivot - (Forward * camDist);
            float camGround = terrain.GetHeightAt(desiredCamPos.X, desiredCamPos.Z) + 1.5f;
            if (desiredCamPos.Y < camGround)
            {
                desiredCamPos.Y = camGround;
            }

            Position = desiredCamPos;
            Vector3 lookTarget = shoulderPivot + (Forward * 80f);
            AimDirection = Vector3.Normalize(lookTarget - Position);
            View = Matrix.CreateLookAt(Position, lookTarget, Vector3.Up);
        }
    }
}