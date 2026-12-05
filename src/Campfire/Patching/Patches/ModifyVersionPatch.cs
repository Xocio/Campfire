using System.Collections.Generic;
using System.Linq;
using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace Campfire.Patching.Patches
{
    /// <summary>
    /// Restores the Minecraft version card on the "Modify version" page.
    /// </summary>
    /// <remarks>
    /// <c>PageDownloadModify.LoadInstanceFinished</c> sets <c>CardMinecraft.Visibility</c> from a developer key check.
    /// The patch replaces that expression with <c>Visibility.Visible</c>:
    /// <code>
    /// CardMinecraft.Visibility = Visibility.Visible;
    /// </code>
    /// </remarks>
    internal sealed class ModifyVersionPatch : Patch
    {
        private const string PageType = "PCL.PageDownloadModify";
        private const string MethodName = "LoadInstanceFinished";
        private const string CardGetter = "get_CardMinecraft";
        private const string VisibilitySetter = "set_Visibility";
        private const int VisibilityVisible = 0;

        protected override string TextKey => "ModifyVersion";

        public override bool IsRequired => false;

        public override bool IsHiddenWhenNotFound => true;

        protected override MethodDef FindTarget(ModuleDef module)
        {
            return ModuleQuery.FindMethod(module, PageType, MethodName, 1);
        }

        protected override PatchState GetState(ModuleDef module, MethodDef target)
        {
            var instructions = target.Body.Instructions;
            if (!TryFindVisibilityValue(instructions, out int start, out int end))
                return PatchState.NotFound;

            if (Enumerable.Range(start, end - start + 1).Any(i => DeveloperKeyGate.IsCheck(instructions[i])))
                return PatchState.Pending;

            var value = instructions[start];
            bool visible = start == end && value.IsLdcI4() && value.GetLdcI4Value() == VisibilityVisible;
            return visible ? PatchState.Applied : PatchState.NotFound;
        }

        protected override void Apply(ModuleDef module, MethodDef target)
        {
            var instructions = target.Body.Instructions;
            if (!TryFindVisibilityValue(instructions, out int start, out int end))
                throw new PatchException("Minecraft card visibility assignment not found");

            IlEditor.ReplaceRange(target.Body, start, end, new[]
            {
                Instruction.Create(OpCodes.Ldc_I4, VisibilityVisible),
            });
        }

        /// <summary>
        /// Locates the instructions between <c>get_CardMinecraft</c> and the following <c>set_Visibility</c>,
        /// which compute the new visibility.
        /// </summary>
        private static bool TryFindVisibilityValue(IList<Instruction> instructions, out int start, out int end)
        {
            start = end = -1;
            int card = ModuleQuery.IndexOf(instructions, i => IsCallNamed(i, CardGetter));
            if (card < 0)
                return false;
            int setter = ModuleQuery.IndexOf(instructions, i => IsCallNamed(i, VisibilitySetter), card + 1);
            if (setter < card + 2)
                return false;

            start = card + 1;
            end = setter - 1;
            return true;
        }

        private static bool IsCallNamed(Instruction instruction, string name)
        {
            return (instruction.OpCode.Code == Code.Call || instruction.OpCode.Code == Code.Callvirt)
                && instruction.Operand is IMethod method
                && method.Name == name;
        }
    }
}
