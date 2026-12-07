using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace ScreenshotBoard.Installer
{
    internal static class SetupUiSmoke
    {
        [STAThread]
        private static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            var paths = InstallPaths.CreateSandbox(args[0]);
            using (var form = new SetupForm(paths, false))
            {
                if (args[2] == "150")
                    form.Scale(new SizeF(1.5f, 1.5f));

                Exception failure = null;
                form.Shown += delegate
                {
                    try
                    {
                        var action = (Button)form.AcceptButton;
                        var cancel = (Button)form.CancelButton;
                        var status = form.Controls.OfType<Label>().Single(label => label.AutoEllipsis);
                        var logo = form.Controls.OfType<Panel>().SelectMany(panel => panel.Controls.OfType<PictureBox>()).Single();

                        if (status.Bounds.IntersectsWith(action.Bounds) || status.Bounds.IntersectsWith(cancel.Bounds))
                            throw new InvalidOperationException("The status overlaps the action row.");
                        if (!form.ClientRectangle.Contains(action.Bounds) || !form.ClientRectangle.Contains(cancel.Bounds))
                            throw new InvalidOperationException("A button is clipped by the form.");
                        using (var expected = Image.FromFile(args[3]))
                        using (var actualBitmap = new Bitmap(logo.Image))
                        using (var expectedBitmap = new Bitmap(expected))
                        {
                            if (logo.SizeMode != PictureBoxSizeMode.Zoom || actualBitmap.Size != expectedBitmap.Size)
                                throw new InvalidOperationException("The setup logo was not loaded at its original dimensions.");
                            for (int y = 0; y < actualBitmap.Height; y++)
                            for (int x = 0; x < actualBitmap.Width; x++)
                            {
                                Color expectedColor = expectedBitmap.GetPixel(x, y);
                                Color actualColor = actualBitmap.GetPixel(x, y);
                                if (expectedColor.A == 255 && actualColor.ToArgb() != expectedColor.ToArgb())
                                    throw new InvalidOperationException("The drawn logo source differs from the packaged PNG.");
                            }
                        }

                        var initialSize = form.ClientSize;
                        Capture(form, args[1]);
                        form.FormClosing += delegate
                        {
                            try
                            {
                                if (form.ClientSize != initialSize)
                                    throw new InvalidOperationException("The setup changed size during installation.");
                                Capture(form, Path.ChangeExtension(args[1], ".complete.png"));
                            }
                            catch (Exception exception) { failure = exception; }
                        };

                        form.Controls.OfType<CheckBox>().Single(box => box.Text == Strings.CheckLaunchAfter).Checked = false;
                        form.BeginInvoke(new Action(action.PerformClick));
                    }
                    catch (Exception exception)
                    {
                        failure = exception;
                        form.Close();
                    }
                };
                Application.Run(form);
                if (failure != null) throw failure;
                if (form.ExitCode != 0 || !File.Exists(paths.InstalledExePath))
                    throw new InvalidOperationException("Setup did not install and close successfully.");
            }
            return 0;
        }

        private static void Capture(Form form, string path)
        {
            using (var screenshot = new Bitmap(form.Width, form.Height))
            {
                form.DrawToBitmap(screenshot, new Rectangle(Point.Empty, screenshot.Size));
                screenshot.Save(path, ImageFormat.Png);
            }
        }
    }
}
