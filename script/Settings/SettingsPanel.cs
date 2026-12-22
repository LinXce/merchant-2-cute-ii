using System;
using Godot;

namespace Merchant2CuteII.script.Settings;

/// <summary>找不到子菜单栈时的透明弹窗。窗口的可用区域跟随当前游戏窗口。</summary>
public static class SettingsPanel
{
    public const string PanelName = "Merchant2CuteII_SettingsPanel";

    public static void Toggle(Node host)
    {
        if (host?.GetTree()?.Root?.FindChild(PanelName, true, false) is Window existing)
        {
            existing.Hide();
            existing.QueueFree();
            return;
        }
        if (host != null) Open(host);
    }

    public static void Open(Node host)
    {
        if (host?.GetTree()?.Root is not Window root) return;
        if (root.FindChild(PanelName, true, false) is Window existing && !existing.IsQueuedForDeletion()) return;
        Window? window = null;
        try
        {
            SettingsLocale.Sync();
            window = new Window
            {
                Name = PanelName, Title = SettingsText.Title, Visible = false,
                Borderless = true, Unresizable = true, Exclusive = true, Transient = true,
                TransparentBg = true, Transparent = true,
                ProcessMode = Node.ProcessModeEnum.Always
            };
            void Close()
            {
                if (!GodotObject.IsInstanceValid(window) || window.IsQueuedForDeletion()) return;
                window.Hide();
                window.QueueFree();
            }
            void Center()
            {
                var area = root.GuiEmbedSubwindows ? root.GetVisibleRect().Size : root.Size;
                window.PopupCentered(MerchantSettingsView.PanelSize(area));
            }

            window.CloseRequested += Close;
            window.WindowInput += input =>
            {
                if (input.IsActionPressed("ui_cancel") || input is InputEventKey { Pressed: true, Keycode: Key.Escape })
                {
                    window.SetInputAsHandled();
                    Close();
                }
            };
            window.AddChild(MerchantSettingsView.Create(Close));
            root.AddChild(window);
            root.SizeChanged += Center;
            window.TreeExiting += () => root.SizeChanged -= Center;
            Center();
        }
        catch (Exception ex)
        {
            window?.QueueFree();
            GD.PrintErr($"[Merchant2CuteII] Failed to open settings panel: {ex}");
        }
    }
}
