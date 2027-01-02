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
            foreach (var guest in PassengerRoster.Sorted)
                if (guest.Figure != null) WalkingGuest.Check(guest, stage, material);
            BusinessPassenger.Check(stage, material);
            MarianChecks.Run();
            MarianPassenger.Check(stage);
            SpiderRig.Check(stage);
            OdnozeChecks.Run();
            GuestBook.CheckResources();
            Debug.Log("Sprawdzono chód i gesty gości, 54 ruchy Pająka, dziewięć spotkań z Odnóżem oraz materiały księgi.");
        }
    }
}
#endif
