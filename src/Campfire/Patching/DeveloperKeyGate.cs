using System.Linq;
using dnlib.DotNet;
using dnlib.DotNet.Emit;

namespace Campfire.Patching
{
    /// <summary>
    /// Developer key checks that gate download features inside a method body.
    /// </summary>
    internal static class DeveloperKeyGate
    {
        private const string SecretType = "PCL.ModSecret";
        private const string KeyGetter = "get_HasDeveloperKey";

        /// <summary>Returns whether <paramref name="instruction"/> reads <c>ModSecret.HasDeveloperKey</c>.</summary>
        public static bool IsCheck(Instruction instruction)
        {
            return ModuleQuery.IsCallTo(instruction, SecretType, KeyGetter);
        }

        /// <summary>Returns whether <paramref name="method"/> contains a developer key check.</summary>
        public static bool HasCheck(MethodDef method)
        {
            return method?.Body?.Instructions.Any(IsCheck) == true;
        }

        /// <summary>Replaces every developer key check in <paramref name="method"/> with the constant <c>true</c>.</summary>
        public static void Open(MethodDef method)
        {
            var checks = method.Body.Instructions.Where(IsCheck).ToList();
            if (checks.Count == 0)
                throw new PatchException("developer key check not found");

            foreach (var check in checks)
            {
                check.OpCode = OpCodes.Ldc_I4_1;
                check.Operand = null;
            }
        }
    }
}
