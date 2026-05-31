using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using Timer = System.Timers.Timer;
using ElapsedEventArgs = System.Timers.ElapsedEventArgs;

namespace AssettoCorsaSharedMemory
{
    public delegate void PhysicsUpdatedHandler(object sender, PhysicsEventArgs e);
    public delegate void GraphicsUpdatedHandler(object sender, GraphicsEventArgs e);
    public delegate void StaticInfoUpdatedHandler(object sender, StaticInfoEventArgs e);
    public delegate void GameStatusChangedHandler(object sender, GameStatusEventArgs e);

    public class AssettoCorsaNotStartedException : Exception
    {
        public AssettoCorsaNotStartedException()
            : base("Shared Memory not connected, is Assetto Corsa running and have you run assettoCorsa.Start()?")
        {
        }
    }

    enum AC_MEMORY_STATUS { DISCONNECTED, CONNECTING, CONNECTED }

    public class AssettoCorsa
    {
        private readonly Timer sharedMemoryRetryTimer;
        private AC_MEMORY_STATUS memoryStatus = AC_MEMORY_STATUS.DISCONNECTED;
        public bool IsRunning => memoryStatus == AC_MEMORY_STATUS.CONNECTED;

        private AC_STATUS gameStatus = AC_STATUS.AC_OFF;

        public event GameStatusChangedHandler? GameStatusChanged;
        public event PhysicsUpdatedHandler? PhysicsUpdated;
        public event GraphicsUpdatedHandler? GraphicsUpdated;
        public event StaticInfoUpdatedHandler? StaticInfoUpdated;

        public static readonly Dictionary<AC_STATUS, string> StatusNameLookup = new()
        {
            { AC_STATUS.AC_OFF, "Off" },
            { AC_STATUS.AC_LIVE, "Live" },
            { AC_STATUS.AC_PAUSE, "Pause" },
            { AC_STATUS.AC_REPLAY, "Replay" },
        };

        private MemoryMappedFile? physicsMMF;
        private MemoryMappedFile? graphicsMMF;
        private MemoryMappedFile? staticInfoMMF;

        private readonly Timer physicsTimer;
        private readonly Timer graphicsTimer;
        private readonly Timer staticInfoTimer;

        public AssettoCorsa()
        {
            sharedMemoryRetryTimer = new Timer(2000) { AutoReset = true };
            sharedMemoryRetryTimer.Elapsed += sharedMemoryRetryTimer_Elapsed;

            physicsTimer = new Timer { AutoReset = true };
            physicsTimer.Elapsed += physicsTimer_Elapsed;
            PhysicsInterval = 10;

            graphicsTimer = new Timer { AutoReset = true };
            graphicsTimer.Elapsed += graphicsTimer_Elapsed;
            GraphicsInterval = 1000;

            staticInfoTimer = new Timer { AutoReset = true };
            staticInfoTimer.Elapsed += staticInfoTimer_Elapsed;
            StaticInfoInterval = 1000;

            Stop();
        }

        public void Start() => sharedMemoryRetryTimer.Start();

        private void sharedMemoryRetryTimer_Elapsed(object? sender, ElapsedEventArgs e)
        {
            ConnectToSharedMemory();
        }

        private bool ConnectToSharedMemory()
        {
            try
            {
                memoryStatus = AC_MEMORY_STATUS.CONNECTING;
                physicsMMF = MemoryMappedFile.OpenExisting("Local\\acpmf_physics");
                graphicsMMF = MemoryMappedFile.OpenExisting("Local\\acpmf_graphics");
                staticInfoMMF = MemoryMappedFile.OpenExisting("Local\\acpmf_static");

                staticInfoTimer.Start();
                ProcessStaticInfo();
                graphicsTimer.Start();
                ProcessGraphics();
                physicsTimer.Start();
                ProcessPhysics();

                sharedMemoryRetryTimer.Stop();
                memoryStatus = AC_MEMORY_STATUS.CONNECTED;
                return true;
            }
            catch (FileNotFoundException)
            {
                staticInfoTimer.Stop();
                graphicsTimer.Stop();
                physicsTimer.Stop();
                return false;
            }
        }

        public void Stop()
        {
            memoryStatus = AC_MEMORY_STATUS.DISCONNECTED;
            sharedMemoryRetryTimer.Stop();
            physicsTimer.Stop();
            graphicsTimer.Stop();
            staticInfoTimer.Stop();
        }

        public double PhysicsInterval
        {
            get => physicsTimer.Interval;
            set => physicsTimer.Interval = value;
        }

        public double GraphicsInterval
        {
            get => graphicsTimer.Interval;
            set => graphicsTimer.Interval = value;
        }

        public double StaticInfoInterval
        {
            get => staticInfoTimer.Interval;
            set => staticInfoTimer.Interval = value;
        }

        public virtual void OnPhysicsUpdated(PhysicsEventArgs e) =>
            PhysicsUpdated?.Invoke(this, e);

        public virtual void OnGraphicsUpdated(GraphicsEventArgs e)
        {
            GraphicsUpdated?.Invoke(this, e);
            if (gameStatus != e.Graphics.Status)
            {
                gameStatus = e.Graphics.Status;
                GameStatusChanged?.Invoke(this, new GameStatusEventArgs(gameStatus));
            }
        }

        public virtual void OnStaticInfoUpdated(StaticInfoEventArgs e) =>
            StaticInfoUpdated?.Invoke(this, e);

        private void physicsTimer_Elapsed(object? sender, ElapsedEventArgs e) => ProcessPhysics();
        private void graphicsTimer_Elapsed(object? sender, ElapsedEventArgs e) => ProcessGraphics();
        private void staticInfoTimer_Elapsed(object? sender, ElapsedEventArgs e) => ProcessStaticInfo();

        private void ProcessPhysics()
        {
            if (memoryStatus == AC_MEMORY_STATUS.DISCONNECTED) return;
            try { OnPhysicsUpdated(new PhysicsEventArgs(ReadPhysics())); }
            catch (AssettoCorsaNotStartedException) { }
        }

        private void ProcessGraphics()
        {
            if (memoryStatus == AC_MEMORY_STATUS.DISCONNECTED) return;
            try { OnGraphicsUpdated(new GraphicsEventArgs(ReadGraphics())); }
            catch (AssettoCorsaNotStartedException) { }
        }

        private void ProcessStaticInfo()
        {
            if (memoryStatus == AC_MEMORY_STATUS.DISCONNECTED) return;
            try { OnStaticInfoUpdated(new StaticInfoEventArgs(ReadStaticInfo())); }
            catch (AssettoCorsaNotStartedException) { }
        }

        public Physics ReadPhysics()
        {
            if (memoryStatus == AC_MEMORY_STATUS.DISCONNECTED || physicsMMF == null)
                throw new AssettoCorsaNotStartedException();
            return ReadStruct<Physics>(physicsMMF);
        }

        public Graphics ReadGraphics()
        {
            if (memoryStatus == AC_MEMORY_STATUS.DISCONNECTED || graphicsMMF == null)
                throw new AssettoCorsaNotStartedException();
            return ReadStruct<Graphics>(graphicsMMF);
        }

        public StaticInfo ReadStaticInfo()
        {
            if (memoryStatus == AC_MEMORY_STATUS.DISCONNECTED || staticInfoMMF == null)
                throw new AssettoCorsaNotStartedException();
            return ReadStruct<StaticInfo>(staticInfoMMF);
        }

        private static T ReadStruct<T>(MemoryMappedFile mmf) where T : struct
        {
            using var stream = mmf.CreateViewStream();
            using var reader = new BinaryReader(stream);
            var size = Marshal.SizeOf(typeof(T));
            var bytes = reader.ReadBytes(size);
            var handle = GCHandle.Alloc(bytes, GCHandleType.Pinned);
            var data = (T)Marshal.PtrToStructure(handle.AddrOfPinnedObject(), typeof(T))!;
            handle.Free();
            return data;
        }
    }
}
