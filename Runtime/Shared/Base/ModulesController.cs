using System.Collections.Generic;
using UnityEngine;

namespace LOGIYGames
{
    public class ModulesController : MonoBehaviour
    {
        private IModule[] modules = System.Array.Empty<IModule>();

        private void Awake()
        {
            var components = GetComponents<MonoBehaviour>();
            var foundModules = new List<IModule>(components.Length);

            for (var i = 0; i < components.Length; i++)
            {
                if (components[i] is IModule module)
                    foundModules.Add(module);
            }

            modules = foundModules.ToArray();

            for (var i = 0; i < modules.Length; i++)
                modules[i].Initialize();

            for (var i = 1; i < modules.Length; i++)
            {
                var module = modules[i];
                var j = i - 1;

                while (j >= 0 && modules[j].ModulePriority > module.ModulePriority)
                {
                    modules[j + 1] = modules[j];
                    j--;
                }

                modules[j + 1] = module;
            }

        }

        private void Update()
        {
            for (var i = 0; i < modules.Length; i++)
            {
                var module = modules[i];
                if (module.Enabled)
                    module.OnUpdate(Time.deltaTime);
            }
        }

        private void FixedUpdate()
        {
            for (var i = 0; i < modules.Length; i++)
            {
                var module = modules[i];
                if (module.Enabled)
                    module.OnFixedUpdate(Time.fixedDeltaTime);
            }
        }

        private void LateUpdate()
        {
            for (var i = 0; i < modules.Length; i++)
            {
                var module = modules[i];
                if (module.Enabled)
                    module.OnLateUpdate(Time.deltaTime);
            }
        }
    }
}
