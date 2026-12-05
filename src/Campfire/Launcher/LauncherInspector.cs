using System;
using System.IO;
using System.Linq;
using dnlib.DotNet;
using Campfire.Patching;

namespace Campfire.Launcher
{
    /// <summary>
    /// Determines whether a file is the official launcher and whether its download feature is disabled.
    /// </summary>
    internal static class LauncherInspector
    {
        public static LauncherReport Inspect(string path)
        {
            if (!File.Exists(path))
                return NotLauncher(path, "Inspect.FileMissing");

            ModuleDefMD module;
            try
            {
                module = LoadModule(File.ReadAllBytes(path));
            }
            catch (BadImageFormatException)
            {
                // A community edition bundle is inspected as a bundle.
                LauncherReport community;
                return CommunityLauncher.TryInspect(path, out community)
                    ? community
                    : NotLauncher(path, "Inspect.NotOfficial");
            }
            catch (IOException ex)
            {
                return NotLauncher(path, "Inspect.ReadFailed", ex.Message);
            }
            catch (UnauthorizedAccessException)
            {
                return NotLauncher(path, "Inspect.AccessDenied");
            }

            using (module)
                return Inspect(path, module);
        }

        public static LauncherReport Inspect(string path, ModuleDefMD module)
        {
            if (module.Assembly == null || module.Assembly.Name != LauncherSignature.AssemblyName)
                return NotLauncher(path, "Inspect.NotOfficial");

            string version = module.Assembly.Version.ToString();
            var patches = PatchCatalog.All
                .Select(p => new PatchReport(p, p.GetState(module)))
                .Where(p => !(p.IsHiddenWhenNotFound && p.State == PatchState.NotFound))
                .ToList();
            var required = patches.Where(p => p.IsRequired).ToList();
            bool hasMarker = module.Resources.Any(r => r.Name == LauncherSignature.PatchMarkerResource);

            // A missing patch point only counts when something is disabled.
            LauncherStatus status;
            string messageKey;
            if (required.All(p => p.State != PatchState.Pending))
            {
                status = hasMarker ? LauncherStatus.Patched : LauncherStatus.NotBlocked;
                messageKey = hasMarker ? "Inspect.Patched" : "Inspect.NotBlocked";
            }
            else if (required.All(p => p.State != PatchState.NotFound))
            {
                status = LauncherStatus.Blocked;
                messageKey = "Inspect.Blocked";
            }
            else
            {
                status = LauncherStatus.Unsupported;
                messageKey = "Inspect.Unsupported";
            }

            return new LauncherReport(path, version, status, patches, messageKey);
        }

        internal static ModuleDefMD LoadModule(byte[] data)
        {
            return ModuleDefMD.Load(data, new ModuleCreationOptions { TryToLoadPdbFromDisk = false });
        }

        private static LauncherReport NotLauncher(string path, string messageKey, params object[] args)
        {
            return new LauncherReport(path, null, LauncherStatus.NotLauncher, Array.Empty<PatchReport>(), messageKey, args);
        }
    }
}
