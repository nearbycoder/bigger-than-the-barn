using System.Collections.Generic;
using UnityEngine;

namespace Bttb
{
    /// <summary>Everybody who lives here: villagers, granny, farmer, knights, the cat, the dog, geese, sheep, birds, jackdaws and other helpers. They see how big you are and behave accordingly. OWNER: folk agent.</summary>
    public sealed class Folk : MonoBehaviour
    {
        /// <summary>People within r of p run, bow, wave or throw things: "scare", "bow", "cheer", "look".</summary>
        public void React(Vector3 p, float r, string how) { } public Vector3 CatPos; public Vector3 GrannyPos;
        public void Build() { }
    }
}
