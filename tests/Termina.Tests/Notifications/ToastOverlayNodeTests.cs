// Copyright (c) Petabridge, LLC. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using Microsoft.Extensions.Time.Testing;
using R3;
using Termina.Layout;
using Termina.Notifications;
using Termina.Rendering;
using Termina.Terminal;

namespace Termina.Tests.Notifications;

public class ToastOverlayNodeTests
{
    [Fact]
    public void Render_UsesTopLeftPlacement_WhenConfigured()
    {
        var toastService = new TestToastService();
        var node = new ToastOverlayNode(toastService);
        var terminal = new VirtualTerminal(40, 8);
        var context = new RegionRenderContext(terminal, 0, 0, 40, 8);

        toastService.Show("Copied", new ToastOptions(Position: ToastPosition.TopLeft));
        node.Render(context, new Rect(0, 0, 40, 8));

        Assert.Equal('╭', terminal.GetChar(1, 1));
    }

    [Fact]
    public void Render_UsesBottomCenterPlacement_WhenConfigured()
    {
        var toastService = new TestToastService();
        var node = new ToastOverlayNode(toastService);
        var terminal = new VirtualTerminal(40, 8);
        var context = new RegionRenderContext(terminal, 0, 0, 40, 8);

        toastService.Show("Copied", new ToastOptions(Position: ToastPosition.BottomCenter));
        node.Render(context, new Rect(0, 0, 40, 8));

        var expectedX = (40 - 12) / 2;
        Assert.Equal('╭', terminal.GetChar(expectedX, 4));
    }

    [Fact]
    public void Render_CjkMessage_SizesPanelByDisplayColumns()
    {
        var toastService = new TestToastService();
        var node = new ToastOverlayNode(toastService);
        var terminal = new VirtualTerminal(40, 8);
        var context = new RegionRenderContext(terminal, 0, 0, 40, 8);

        toastService.Show("已复制", new ToastOptions(Position: ToastPosition.TopLeft));
        node.Render(context, new Rect(0, 0, 40, 8));

        Assert.Equal('已', terminal.GetChar(5, 2));
        Assert.Equal('制', terminal.GetChar(9, 2));
        Assert.Equal('│', terminal.GetChar(12, 2));
    }

    [Fact]
    public void Render_CompletesCurrentToast_WhenDismissTimerFiresDuringRender()
    {
        var timeProvider = new FakeTimeProvider();
        using var toastService = new ToastService(timeProvider);
        using var node = new ToastOverlayNode(toastService);
        var terminal = new VirtualTerminal(40, 8);
        var bounds = new Rect(0, 0, 40, 8);
        toastService.Show("Copied", new ToastOptions(Duration: TimeSpan.FromSeconds(2), Position: ToastPosition.TopLeft));

        // In production, the dismiss timer runs on another thread and can clear the toast at any point of a render.
        node.Render(
            new CallbackRenderContext(
                new RegionRenderContext(terminal, 0, 0, 40, 8),
                () => timeProvider.Advance(TimeSpan.FromSeconds(2))),
            bounds);

        Assert.Equal('╭', terminal.GetChar(1, 1));

        terminal.Clear();
        node.Render(new RegionRenderContext(terminal, 0, 0, 40, 8), bounds);
        Assert.Equal(' ', terminal.GetChar(1, 1));
    }

    private sealed class CallbackRenderContext(IRenderContext inner, Action beforeSubContext) : IRenderContext
    {
        public int Width => inner.Width;
        public int Height => inner.Height;
        public void WriteAt(int x, int y, string text) => inner.WriteAt(x, y, text);
        public void WriteAt(int x, int y, char c) => inner.WriteAt(x, y, c);
        public void SetForeground(Color color) => inner.SetForeground(color);
        public void SetBackground(Color color) => inner.SetBackground(color);
        public void ResetColors() => inner.ResetColors();
        public void SetDecoration(TextDecoration decoration) => inner.SetDecoration(decoration);
        public void ApplyStyle(TextStyle style) => inner.ApplyStyle(style);
        public void Fill(int x, int y, int width, int height, char c = ' ') => inner.Fill(x, y, width, height, c);
        public void Clear() => inner.Clear();

        public IRenderContext CreateSubContext(Rect bounds)
        {
            beforeSubContext();
            return inner.CreateSubContext(bounds);
        }
    }

    private sealed class TestToastService : IToastService
    {
        private readonly Subject<ToastMessage?> _subject = new();

        public Observable<ToastMessage?> CurrentToast => _subject;

        public void Show(string message, ToastOptions? options = null)
        {
            _subject.OnNext(new ToastMessage(message, options?.Position ?? ToastPosition.BottomRight));
        }
    }
}
