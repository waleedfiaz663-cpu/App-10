using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows;
using Microsoft.Win32;

namespace Question2_FileSearch
{
    public partial class MainWindow : Window
    {
        private readonly BackgroundWorker _worker;

        public MainWindow()
        {
            InitializeComponent();

            _worker = new BackgroundWorker
            {
                WorkerReportsProgress = true,
                WorkerSupportsCancellation = true
            };

            _worker.DoWork += Worker_DoWork;
            _worker.ProgressChanged += Worker_ProgressChanged;
            _worker.RunWorkerCompleted += Worker_RunWorkerCompleted;
        }

        private void BtnBrowse_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFolderDialog
            {
                Title = "Select a folder to search"
            };

            if (dialog.ShowDialog() == true)
            {
                txtFolderPath.Text = dialog.FolderName;
            }
        }

        private void BtnStart_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtFolderPath.Text) || !Directory.Exists(txtFolderPath.Text))
            {
                MessageBox.Show("Please browse and select a valid folder first.", "Missing Folder",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            
            var extensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (chkTxt.IsChecked == true) extensions.Add(".txt");
            if (chkPdf.IsChecked == true) extensions.Add(".pdf");
            if (chkDocx.IsChecked == true) extensions.Add(".docx");
            if (chkCs.IsChecked == true) extensions.Add(".cs");

            if (extensions.Count == 0)
            {
                MessageBox.Show("Please select at least one file type checkbox.", "No File Types Selected",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

           
            lstResults.Items.Clear();
            btnStart.IsEnabled = false;
            btnBrowse.IsEnabled = false;
            btnStop.IsEnabled = true;
            progressBar.IsIndeterminate = true;
            lblStatus.Text = "Searching...";

           
            var searchArgs = new SearchParameters
            {
                RootFolder = txtFolderPath.Text,
                Extensions = extensions
            };

            _worker.RunWorkerAsync(searchArgs);
        }

        private void BtnStop_Click(object sender, RoutedEventArgs e)
        {
            if (_worker.IsBusy)
            {
                btnStop.IsEnabled = false;
                lblStatus.Text = "Stopping search...";
                _worker.CancelAsync();
            }
        }

       
        private void Worker_DoWork(object sender, DoWorkEventArgs e)
        {
            var args = (SearchParameters)e.Argument;
            int matchCount = 0;

            SearchDirectoryRecursive(args.RootFolder, args.Extensions, e, ref matchCount);

            e.Result = matchCount;
        }

        private void SearchDirectoryRecursive(string currentDir, HashSet<string> extensions, DoWorkEventArgs e, ref int matchCount)
        {
            if (_worker.CancellationPending)
            {
                e.Cancel = true;
                return;
            }

            try
            {
               
                foreach (string file in Directory.EnumerateFiles(currentDir))
                {
                    if (_worker.CancellationPending)
                    {
                        e.Cancel = true;
                        return;
                    }

                    string ext = Path.GetExtension(file);
                    if (extensions.Contains(ext))
                    {
                        matchCount++;
                        
                        _worker.ReportProgress(matchCount, file);
                    }
                }

                
                foreach (string subDir in Directory.EnumerateDirectories(currentDir))
                {
                    if (_worker.CancellationPending)
                    {
                        e.Cancel = true;
                        return;
                    }

                    SearchDirectoryRecursive(subDir, extensions, e, ref matchCount);
                }
            }
            catch (UnauthorizedAccessException)
            {
                
            }
            catch (PathTooLongException)
            {
               
            }
        }

       
        private void Worker_ProgressChanged(object sender, ProgressChangedEventArgs e)
        {
            if (e.UserState is string filePath)
            {
                lstResults.Items.Add(filePath);
                lblStatus.Text = $"Found {e.ProgressPercentage} file(s)...";
            }
        }

       
        private void Worker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            btnStart.IsEnabled = true;
            btnBrowse.IsEnabled = true;
            btnStop.IsEnabled = false;
            progressBar.IsIndeterminate = false;

            if (e.Cancelled)
            {
                lblStatus.Text = $"Search stopped by user. Total found: {lstResults.Items.Count} file(s).";
            }
            else if (e.Error != null)
            {
                lblStatus.Text = "An error occurred during search.";
                MessageBox.Show(e.Error.Message, "Search Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            else
            {
                lblStatus.Text = $"Search completed. Found {e.Result} matching file(s).";
            }
        }

        private class SearchParameters
        {
            public string RootFolder { get; set; }
            public HashSet<string> Extensions { get; set; }
        }
    }
}