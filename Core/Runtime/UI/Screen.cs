using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using Object = UnityEngine.Object;

namespace Heartwood.UI
{
    public abstract class Screen
    {
        protected abstract string Address { get; }

        // A prefab in a Resources folder to use when the project has no addressable at
        // Address, so a built-in Screen works before the game has supplied its own.
        private protected virtual string FallbackResource => null;

        public bool IsPrepared { get; private set; }
        public virtual bool IsModal => false;
        public GameObject Root { get; private set; }

        // The stack this screen was pushed onto.
        internal ScreenManager Owner { get; set; }

        // Closes this screen wherever it is in its stack.
        public Task CloseAsync() => Owner != null ? Owner.CloseAsync(this) : Task.CompletedTask;
        public void Close() => Core.FireAndForget(CloseAsync());

        // For a Screen that can build its UI in code: BuildRoot is used when there is no
        // addressable at Address (or Address is null).
        protected virtual bool BuildsOwnRoot => false;
        protected virtual GameObject BuildRoot(Transform parent) => null;

        // Linked to Core.Instance.Token, created in PrepareAsync and cancelled+disposed
        // in Dispose. Not exposed as a property — the public entry points below snapshot
        // the token before forwarding, so subclasses receive it as a parameter and can
        // hold a local copy across awaits without worrying about _cts going null.
        private CancellationTokenSource _cts;

        private AsyncOperationHandle<GameObject> _handle;

        // Load the prefab via Addressables and run the subclass's SetupAsync. Idempotent:
        // a Screen can be Dispose'd and re-Prepared (that's the whole point of the
        // hide-by-unload model — covered screens release their assets and reload on reveal).
        public async Task PrepareAsync(Transform parent)
        {
            if (IsPrepared) return;

            _cts = CancellationTokenSource.CreateLinkedTokenSource(Core.Instance.Token);
            var token = _cts.Token;

            if (BuildsOwnRoot && (Address == null || !await HasAddressAsync(Address)))
            {
                token.ThrowIfCancellationRequested();
                Root = BuildRoot(parent);
                await FinishPrepareAsync(token);
                return;
            }

            if (FallbackResource != null && !await HasAddressAsync(Address))
            {
                token.ThrowIfCancellationRequested();
                var fallback = Resources.Load<GameObject>(FallbackResource);
                if (fallback == null)
                {
                    Dispose();
                    throw new Exception($"Failed to load {FallbackResource} from Resources.");
                }

                Root = Object.Instantiate(fallback, parent);
                await FinishPrepareAsync(token);
                return;
            }

            // Addressables.InstantiateAsync doesn't accept a CancellationToken — if we
            // get cancelled mid-load, we let the load finish, then release the instance.
            _handle = Addressables.InstantiateAsync(Address, parent);
            await using CancellationTokenRegistration ctr = token.Register(Dispose);
            await _handle.Task;            
            token.ThrowIfCancellationRequested();
            
            if (_handle.Status != AsyncOperationStatus.Succeeded)
            {
                try
                {
                    throw _handle.OperationException ?? new Exception($"Failed to load {Address}");
                }
                finally
                {
                    Dispose();
                }
            }

            Root = _handle.Result;
            await FinishPrepareAsync(token);
        }

        private static async Task<bool> HasAddressAsync(string address)
        {
            try
            {
                var handle = Addressables.LoadResourceLocationsAsync(address, typeof(GameObject));
                await handle.Task;
                var found = handle.Status == AsyncOperationStatus.Succeeded && handle.Result.Count > 0;
                if (handle.IsValid()) Addressables.Release(handle);
                return found;
            }
            catch (Exception e)
            {
                // Addressables that can't initialize mustn't take the fallback down with it.
                Debug.LogWarning($"Couldn't ask Addressables about {address}: {e.Message}");
                return false;
            }
        }

        private async Task FinishPrepareAsync(CancellationToken token)
        {
            Root.SetActive(false);
            
            try
            {
                await SetupAsync(token);
            }
            catch
            {
                Dispose();
                throw;
            }

            IsPrepared = true;
        }

        protected virtual Task SetupAsync(CancellationToken ct) => Task.CompletedTask;

        // Public entry points below snapshot _cts.Token before forwarding to the virtual
        // overload. Subclasses override the CT-taking overload and hold a local copy of
        // the token — that way the token stays observable across awaits even if the
        // screen is Disposed mid-flight (which nulls _cts).

        // Optional intro animation, played by ScreenManager after Push completes (i.e.,
        // after PrepareAsync and Show). Default is a no-op. Not played when the screen
        // is revealed by a Pop.
        public Task IntroAsync()
        {
            if (_cts == null)
                throw new InvalidOperationException(
                    $"{GetType().Name}.IntroAsync called while not prepared.");
            return IntroAsync(_cts.Token);
        }

        protected virtual Task IntroAsync(CancellationToken ct) => Task.CompletedTask;

        // Optional outro animation, played by ScreenManager during Pop before Dispose.
        // Default is a no-op. Not played when the screen is hidden (unloaded) by another
        // screen being pushed on top.
        public Task OutroAsync()
        {
            if (_cts == null)
                throw new InvalidOperationException(
                    $"{GetType().Name}.OutroAsync called while not prepared.");
            return OutroAsync(_cts.Token);
        }

        protected virtual Task OutroAsync(CancellationToken ct) => Task.CompletedTask;

        public void Show()
        {
            if (Root != null) Root.SetActive(true);
        }

        public void Hide()
        {
            Root?.SetActive(false);
        }

        // Release Addressables handle and destroy the instantiated GameObject. After
        // Dispose, IsPrepared is false and the Screen object can be PrepareAsync'd again
        // (reverting it to a loaded state).
        public virtual void Dispose()
        {
            DisposeCts();
            ReleaseHandle();
        }

        private void ReleaseHandle()
        {
            if (_handle.IsValid())
                Addressables.ReleaseInstance(_handle);
            else if (Root != null)
                Object.Destroy(Root);   // instantiated from FallbackResource
            Root = null;
            IsPrepared = false;
        }

        
        private bool _disposing = false;
        private void DisposeCts()
        {
            if (_cts == null || _disposing) return;
            _disposing = true;
            _cts.Cancel();
            _cts.Dispose();
            _cts = null;
            _disposing = false;
        }
    }
}
