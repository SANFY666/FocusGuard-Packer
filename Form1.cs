using System;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace FocusGuard_Packer
{
    public partial class Form1 : Form
    {
        private bool isPacking = false;

        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effect = DragDropEffects.Copy;
                if (!isPacking) 
                {
                    lblStatus.Text = "Відпускай!";
                    lblStatus.ForeColor = Color.DodgerBlue;
                }
            }
        }

        private async void Form1_DragDrop(object sender, DragEventArgs e)
        {
            if (isPacking) return; 

            string[] droppedItems = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (droppedItems.Length > 0)
            {
                string path = droppedItems[0];
                if (Directory.Exists(path))
                {
                    await PackFolderAsync(path);
                }
                else
                {
                    lblStatus.Text = "Перетягни папку з фотографіями сюди";
                    lblStatus.ForeColor = Color.DarkGray;
                    MessageBox.Show("Будь ласка, перетягуй цілу папку, а не окремі файли.", "Увага", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private async void btnPack_Click(object sender, EventArgs e)
        {
            if (isPacking) return; 

            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.ValidateNames = false;
                ofd.CheckFileExists = false;
                ofd.CheckPathExists = true;
                ofd.FileName = "Вибери папку";
                ofd.Filter = "Папки|\n";

                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    string sourceFolder = Path.GetDirectoryName(ofd.FileName);

                    if (!string.IsNullOrWhiteSpace(sourceFolder) && Directory.Exists(sourceFolder))
                    {
                        await PackFolderAsync(sourceFolder);
                    }
                }
            }
        }

        private async Task PackFolderAsync(string sourceFolder)
        {
            isPacking = true;

            string folderName = new DirectoryInfo(sourceFolder).Name;
            string parentDir = Path.GetDirectoryName(sourceFolder);

            if (parentDir == null)
            {
                isPacking = false;
                return;
            }

            string datFilePath = Path.Combine(parentDir, $"{folderName}.dat");

            btnPack.Text = "Пакування...";

            progressBar1.Value = 0;
            progressBar1.Visible = true;
            lblStatus.Text = $"Пакую {folderName}... 0%";
            lblStatus.ForeColor = Color.Orange;
            this.Cursor = Cursors.WaitCursor;

            var progress = new Progress<int>(percent =>
            {
                progressBar1.Value = percent;
                lblStatus.Text = $"Пакую {folderName}... {percent}%";
            });

            try
            {
                if (File.Exists(datFilePath))
                    File.Delete(datFilePath);

                await Task.Run(() => CreateZipWithProgress(sourceFolder, datFilePath, progress));

                lblStatus.Text = "Успішно запаковано!";
                lblStatus.ForeColor = Color.LimeGreen;
                MessageBox.Show($"Файл створено!\nФайл: {folderName}.dat", "Успіх", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Помилка пакування!";
                lblStatus.ForeColor = Color.Red;
                MessageBox.Show($"Сталася помилка:\n{ex.Message}", "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                isPacking = false;
                btnPack.Text = "Запакувати папку";
                this.Cursor = Cursors.Default;

                await Task.Delay(3000);
                progressBar1.Visible = false;
                if (lblStatus.Text == "Успішно запаковано!" || lblStatus.Text == "Помилка пакування!")
                {
                    lblStatus.Text = "Перетягни папку з фотографіями сюди";
                    lblStatus.ForeColor = Color.DarkGray;
                }
            }
        }

        private void CreateZipWithProgress(string sourceFolder, string destinationFilePath, IProgress<int> progress)
        {
            string[] files = Directory.GetFiles(sourceFolder, "*", SearchOption.AllDirectories);
            int totalFiles = files.Length;
            int processedFiles = 0;

            if (totalFiles == 0) return;

            using (FileStream zipToOpen = new FileStream(destinationFilePath, FileMode.Create))
            {
                using (ZipArchive archive = new ZipArchive(zipToOpen, ZipArchiveMode.Create))
                {
                    foreach (string file in files)
                    {
                        string relativePath = file.Substring(sourceFolder.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                        archive.CreateEntryFromFile(file, relativePath);

                        processedFiles++;
                        int percentComplete = (int)((processedFiles / (float)totalFiles) * 100);
                        progress?.Report(percentComplete);
                    }
                }
            }
        }
    }
}