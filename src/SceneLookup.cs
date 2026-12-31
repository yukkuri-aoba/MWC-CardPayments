using System;
using UnityEngine;

namespace CardPayments
{
    internal static class SceneLookup
    {
        /// <summary>LOD などで非アクティブになっている子も含めてパスで探す。見つからなければ例外。</summary>
        public static Transform Find(string path)
        {
            int slash = path.IndexOf('/');
            GameObject root = GameObject.Find("/" + (slash < 0 ? path : path.Substring(0, slash)));
            Transform result = root == null ? null : slash < 0 ? root.transform : root.transform.Find(path.Substring(slash + 1));
            if (result == null)
                throw new Exception("not found: " + path);
            return result;
        }

        public static PlayMakerFSM FindFsm(Transform target, string fsmName)
        {
            foreach (PlayMakerFSM fsm in target.GetComponents<PlayMakerFSM>())
            {
                if (fsm.FsmName == fsmName)
                    return fsm;
            }
            throw new Exception("FSM not found: " + target.name + "/" + fsmName);
        }
    }
}
