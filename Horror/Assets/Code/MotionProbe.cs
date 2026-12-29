#if UNITY_EDITOR
using UnityEngine;

namespace Winda
{
    // Exercise the same FBX imports, clip sampling and skinned meshes as Play.
    // The caller supplies an empty object in a temporary editor preview scene.
    public static class MotionProbe
    {
        public static void Check(Transform stage, Material material)
        {
            HelenaPassenger.Check(stage, material);
            BusinessPassenger.Check(stage, material);
            MarianChecks.Run();
            MarianPassenger.Check(stage);
            GuestBook.CheckResources();
            Debug.Log("Sprawdzono chód i gesty trojga gości oraz materiały księgi.");
        }
    }
}
#endif
