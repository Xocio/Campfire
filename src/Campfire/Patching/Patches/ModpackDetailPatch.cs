using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace Campfire.Patching.Patches
{
    /// <summary>
    /// Restores the "Install" button on each version in a modpack's detail page.
    /// </summary>
    /// <remarks>
    /// <c>PageDownloadResourceDetail.InitializeStackResourceVersions</c> builds each version item either with
    /// an install action and a secondary "Save" button, or with "Save" only. The install branch is guarded
    /// by a developer key check; the patch sets that check to <c>true</c>.
    /// </remarks>
    internal sealed class ModpackDetailPatch : Patch
    {
        private const string PageType = "PCL.PageDownloadResourceDetail";
        private const string MethodName = "InitializeStackResourceVersions";
        private const string SaveHandler = "Save_Click";
        private const string SecondaryButtonHandlerType = "PCL.MyIconButton/ClickEventHandler";

        protected override string TextKey => "ModpackDetail";

        public override bool IsRequired => false;

        public override bool IsHiddenWhenNotFound => true;

        protected override MethodDef FindTarget(ModuleDef module)
        {
            return ModuleQuery.FindMethod(module, PageType, MethodName, 1);
        }

        protected override PatchState GetState(ModuleDef module, MethodDef target)
        {
            if (DeveloperKeyGate.HasCheck(target))
                return PatchState.Pending;
            return HasInstallBranch(target) ? PatchState.Applied : PatchState.NotFound;
        }

        protected override void Apply(ModuleDef module, MethodDef target)
        {
            DeveloperKeyGate.Open(target);
        }

        /// <summary>Returns whether "Save" is bound as the secondary button of a version item.</summary>
        private static bool HasInstallBranch(MethodDef method)
        {
            var instructions = method.Body.Instructions;
            for (int i = 0; i + 1 < instructions.Count; i++)
            {
                if (instructions[i].OpCode.Code == Code.Ldftn
                    && instructions[i].Operand is IMethod handler && handler.Name == SaveHandler
                    && instructions[i + 1].OpCode.Code == Code.Newobj
                    && instructions[i + 1].Operand is IMethod ctor
                    && ctor.DeclaringType?.FullName == SecondaryButtonHandlerType)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
