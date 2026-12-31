namespace Winda
{
    // The body and the voice of one guest. LiftStation builds it when the guest is needed for the
    // first time and then treats everybody the same way.
    interface IGuestView
    {
        // Once per frame, after the lift and the camera have moved. A guest who is not here hides himself.
        void Pose(NightShift shift);
        // Take the place in front of the player on the passenger page of the menu.
        void Present();
        // Leave at once: a new night, another test or the end of the game.
        void Hide();
        void Dispose();
    }
}
