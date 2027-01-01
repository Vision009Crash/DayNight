using UnityEngine;

public partial class Plugin
{
    GameObject toolbar;
    KAWidget screenClock;

    void ShowTime()
    {
        if (AvAvatar.pToolbar != null && AvAvatar.pToolbar != toolbar) MakeScreenClock();
        if (screenClock == null) return;
        bool visible = skyMap != null && on.Value && clock.Value; if (screenClock.GetVisibility() != visible) screenClock.SetVisibility(visible);
        if (visible) screenClock.SetText(TimeText());
    }

    // a copy of the timer the game shows for glow potions
    void MakeScreenClock()
    {
        toolbar = AvAvatar.pToolbar;
        UiToolbar ui = toolbar.GetComponent<UiToolbar>();
        if (ui == null) return;
        KAWidget potion = ui.FindItem("PotionTimer");
        if (potion == null) return;
        KAWidget timer = potion.FindChildItem("TxtTimer");

        GameObject copy = NGUITools.AddChild(potion.transform.parent.gameObject, timer.gameObject);
        copy.name = "DayNightClock";
        copy.transform.localPosition = new Vector3(50, -280, 0);
        screenClock = copy.GetComponent<KAWidget>();
        ui.AddWidget(screenClock);

        // room for the word Night, in the middle of the frame
        UILabel label = screenClock.GetLabel();
        label.width = 106;
        screenClock.pBackground.width = 124;
        label.transform.localPosition = new Vector3(-9, 0, 0);
    }

    string TimeText()
    {
        string part = "Night";
        if (hour > 4.5f) part = "Sunrise";
        if (hour > 7) part = "Day";
        if (hour > 17) part = "Sunset";
        if (hour > 19.5f) part = "Night";
        if (!onDayMap) part = "Night";
        int minutes = (int)(hour * 60) % 60;
        return part + " " + (int)hour + ":" + minutes.ToString("00");
    }
}