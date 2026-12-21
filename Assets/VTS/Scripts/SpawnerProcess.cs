using System;
using System.Linq;
using UnityEngine;

namespace StarlightLab.VTS
{
    public class SpawnerProcess
    {
        public static SpawnerProcess Instance;

        public static void Init()
        {
            if (Instance != null)
            {
                Debug.Log("What");
                return;
            }

            Instance = new SpawnerProcess();
            TerminalProcess.Instance.Register(
                "spawn",
                (x) =>
                {
                    if (x.Length > 1) Instance.Spawn(x[1], Camera.main);
                    else Debug.LogWarning("spawn {Primitive / Resources Path}    // Spawn Object");
                },
                helpLog: "spawn {Primitive / Resources Path}    // Spawn Object");
        }

        public void Spawn(string path, Camera camera)
        {
            var rPath = path.Replace("\"", "");
            if (Enum.TryParse<PrimitiveType>(rPath, true, out PrimitiveType primitiveType))
            {
                var gameObject = GameObject.CreatePrimitive(primitiveType);
                SetPosition(gameObject, camera);
            }
            else
            {
                var rObject = Resources.Load<GameObject>(rPath);
                if (rObject != null)
                {
                    var gameObject = GameObject.Instantiate(rObject);
                    SetPosition(gameObject, camera);
                }
                else
                {
                    Debug.LogError($"Object {rPath} Not Found");
                }
            }
        }

        public void SetPosition(GameObject gameObject, Camera camera)
        {
            Vector3 origin = camera.transform.position;
            Vector3 direction = camera.transform.forward;
            Vector3 spawnPos;
            RaycastHit hit;

            if (Physics.Raycast(origin, direction, out hit, 5f))
            {
                spawnPos = hit.point + (hit.normal * 0.5f);
            }
            else
            {
                spawnPos = origin + (direction * 5f);
            }

            gameObject.transform.position = spawnPos;
        }

        public void Exit()
        {
            TerminalProcess.Instance.Unregister("spawn");
            Instance = null;
        }
    }
}