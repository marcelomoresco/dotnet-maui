using System;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Xunit;

namespace Microsoft.Maui.Controls.Core.UnitTests
{
	public class ShellSharedPageLeakTests : ShellTestBase
	{
		class SharedPage : ContentPage
		{
		}

		[Fact]
		public void DestroyedWindowReleasesShellWhenPageIsSharedAcrossWindows()
		{
			var services = new ServiceCollection();
			services.AddSingleton<SharedPage>();
			var provider = services.BuildServiceProvider();
			var page = provider.GetRequiredService<SharedPage>();

			CreateAndDestroyWindow(provider, page, out var shellRef, out var windowRef);

			var second = CreateWindowWithSharedPage(provider, out var secondShell);
			((IWindow)second).Created();
			Assert.Same(page, GetShellPage(secondShell));

			AssertCollected(shellRef);
			AssertCollected(windowRef);
			GC.KeepAlive(second);
			GC.KeepAlive(page);
		}

		[MethodImpl(MethodImplOptions.NoInlining)]
		static void CreateAndDestroyWindow(IServiceProvider provider, Page page, out WeakReference shellRef, out WeakReference windowRef)
		{
			var window = CreateWindowWithSharedPage(provider, out var shell);
			((IWindow)window).Created();
			Assert.Same(page, GetShellPage(shell));
			shellRef = new WeakReference(shell);
			windowRef = new WeakReference(window);
			((IWindow)window).Destroying();
		}

		static Page GetShellPage(Shell shell) =>
			((IShellContentController)shell.CurrentItem.CurrentItem.CurrentItem).GetOrCreateContent();

		static Window CreateWindowWithSharedPage(IServiceProvider services, out Shell shell)
		{
			var mauiContext = Substitute.For<IMauiContext>();
			mauiContext.Services.Returns(services);
			var handler = Substitute.For<IViewHandler>();
			handler.MauiContext.Returns(mauiContext);

			shell = new Shell();
			shell.Items.Add(new ShellContent { ContentTemplate = new DataTemplate(typeof(SharedPage)) });
			var window = new Window(shell);
			shell.Handler = handler;
			handler.ClearReceivedCalls();
			return window;
		}

		[MethodImpl(MethodImplOptions.NoInlining)]
		static void AssertCollected(WeakReference reference)
		{
			for (int i = 0; i < 5 && reference.IsAlive; i++)
			{
				GC.Collect();
				GC.WaitForPendingFinalizers();
			}

			Assert.False(reference.IsAlive);
		}
	}
}
