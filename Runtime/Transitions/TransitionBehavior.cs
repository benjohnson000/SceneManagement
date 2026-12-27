using System.Collections;
using UnityEngine;

namespace benjohnson.scenemanagement
{
    public abstract class TransitionBehavior : MonoBehaviour
    {
        public abstract IEnumerator Trigger(float duration, Color color);
    }
}
