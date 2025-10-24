using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Linq;
using System.Windows.Media;

namespace ContractClaimSystem
{
    public partial class MainWindow : Window
    {
        private List<Claim> claims = new List<Claim>();
        private string selectedFilePath = string.Empty;
        private const long MAX_FILE_SIZE = 5 * 1024 * 1024; // 5MB limit
        private readonly string[] ALLOWED_EXTENSIONS = { ".pdf", ".docx", ".xlsx" };

        public MainWindow()
        {
            InitializeComponent();
            UpdateStatusSummary();
            ResetButtonColors();
            btnAll.Background = new SolidColorBrush(Color.FromRgb(0x1E, 0x3A, 0x8A)); // Set All as default active
        }


     

        // Input validation for numbers
        private void NumberValidationTextBox(object sender, System.Windows.Input.TextCompositionEventArgs e)
        {
            e.Handled = !IsTextAllowed(e.Text);
        }

        // NEW METHOD: Decimal validation for hourly rate
        private void DecimalValidationTextBox(object sender, System.Windows.Input.TextCompositionEventArgs e)
        {
            TextBox textBox = sender as TextBox;

            // Allow digits
            if (char.IsDigit(e.Text[0]))
            {
                e.Handled = false;
                return;
            }

            // Allow decimal point, but only one
            if (e.Text == ".")
            {
                e.Handled = textBox.Text.Contains(".");
                return;
            }

            // Allow comma, but only one (and convert to decimal point)
            if (e.Text == ",")
            {
                e.Handled = textBox.Text.Contains(".") || textBox.Text.Contains(",");
                return;
            }

            // Block everything else
            e.Handled = true;
        }

        private static bool IsTextAllowed(string text)
        {
            return text.All(c => char.IsDigit(c) || c == '.');
        }

        private void BtnBrowse_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                OpenFileDialog openFileDialog = new OpenFileDialog
                {
                    Filter = "Supported files (*.pdf, *.docx, *.xlsx)|*.pdf;*.docx;*.xlsx|PDF files (*.pdf)|*.pdf|Word documents (*.docx)|*.docx|Excel files (*.xlsx)|*.xlsx",
                    FilterIndex = 1
                };

                if (openFileDialog.ShowDialog() == true)
                {
                    FileInfo fileInfo = new FileInfo(openFileDialog.FileName);

                    // Check file size
                    if (fileInfo.Length > MAX_FILE_SIZE)
                    {
                        MessageBox.Show($"File size exceeds the 5MB limit. Selected file: {fileInfo.Length / 1024 / 1024}MB", "File Too Large", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    // Check file extension
                    string fileExtension = Path.GetExtension(openFileDialog.FileName).ToLower();
                    if (!ALLOWED_EXTENSIONS.Contains(fileExtension))
                    {
                        MessageBox.Show("Please select only PDF, DOCX, or XLSX files.", "Invalid File Type", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    selectedFilePath = openFileDialog.FileName;
                    txtFileName.Text = Path.GetFileName(selectedFilePath);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error selecting file: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnSubmitClaim_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Validation
                if (!double.TryParse(txtHoursWorked.Text, out double hoursWorked) || hoursWorked <= 0)
                {
                    MessageBox.Show("Please enter valid hours worked (greater than 0)", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // IMPROVED: Hourly rate validation with decimal support
                string rateText = txtHourlyRate.Text.Replace(",", "."); // Convert comma to dot
                if (!decimal.TryParse(rateText, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal hourlyRate) || hourlyRate <= 0)
                {
                    MessageBox.Show("Please enter valid hourly rate (greater than 0). You can use decimals for cents.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (string.IsNullOrWhiteSpace(txtClaimDescription.Text))
                {
                    MessageBox.Show("Please enter a claim description", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (string.IsNullOrEmpty(selectedFilePath))
                {
                    MessageBox.Show("Please select a supporting document", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Create uploads directory if it doesn't exist
                string uploadsDir = Path.Combine(Directory.GetCurrentDirectory(), "Uploads");
                if (!Directory.Exists(uploadsDir))
                    Directory.CreateDirectory(uploadsDir);

                // Copy file to uploads directory
                string fileName = Guid.NewGuid().ToString() + Path.GetExtension(selectedFilePath);
                string destinationPath = Path.Combine(uploadsDir, fileName);
                File.Copy(selectedFilePath, destinationPath, true);

                var newClaim = new Claim
                {
                    ClaimId = "CLM" + (claims.Count + 1).ToString("D3"),
                    Description = txtClaimDescription.Text,
                    Status = "Pending",
                    DocumentName = Path.GetFileName(selectedFilePath),
                    LecturerName = "Current User", // Replace with actual user info
                    HoursWorked = hoursWorked,
                    HourlyRate = hourlyRate,
                    AdditionalNotes = txtAdditionalNotes.Text,
                    SubmissionDate = DateTime.Now,
                    FilePath = destinationPath
                };

                claims.Add(newClaim);
                RefreshDataGrids();

                // Reset form
                txtHoursWorked.Clear();
                txtHourlyRate.Clear();
                txtClaimDescription.Clear();
                txtAdditionalNotes.Clear();
                txtFileName.Text = string.Empty;
                selectedFilePath = string.Empty;

                MessageBox.Show("Claim submitted successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error submitting claim: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnApprove_Click(object sender, RoutedEventArgs e)
        {
            ProcessClaimStatus("Approved");
        }

        private void BtnReject_Click(object sender, RoutedEventArgs e)
        {
            ProcessClaimStatus("Rejected");
        }

        private void ProcessClaimStatus(string newStatus)
        {
            try
            {
                if (dgPendingClaims.SelectedItem is Claim selectedClaim)
                {
                    selectedClaim.Status = newStatus;
                    RefreshDataGrids();
                    MessageBox.Show($"Claim {selectedClaim.ClaimId} has been {newStatus.ToLower()}", "Status Updated", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show("Please select a claim to " + newStatus.ToLower(), "Selection Required", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error updating claim status: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Filter methods for interactive buttons
        private void BtnAll_Click(object sender, RoutedEventArgs e)
        {
            dgLecturerClaims.ItemsSource = null;
            dgLecturerClaims.ItemsSource = claims;
            ResetButtonColors();
            btnAll.Background = new SolidColorBrush(Color.FromRgb(0x1E, 0x3A, 0x8A)); // Darker blue for active
        }

        private void BtnPending_Click(object sender, RoutedEventArgs e)
        {
            var pendingClaims = claims.Where(c => c.Status == "Pending").ToList();
            dgLecturerClaims.ItemsSource = null;
            dgLecturerClaims.ItemsSource = pendingClaims;
            ResetButtonColors();
            btnPending.Background = new SolidColorBrush(Color.FromRgb(0xD9, 0x77, 0x06)); // Darker orange
        }

        private void BtnApproved_Click(object sender, RoutedEventArgs e)
        {
            var approvedClaims = claims.Where(c => c.Status == "Approved").ToList();
            dgLecturerClaims.ItemsSource = null;
            dgLecturerClaims.ItemsSource = approvedClaims;
            ResetButtonColors();
            btnApproved.Background = new SolidColorBrush(Color.FromRgb(0x05, 0x97, 0x69)); // Darker green
        }

        private void BtnRejected_Click(object sender, RoutedEventArgs e)
        {
            var rejectedClaims = claims.Where(c => c.Status == "Rejected").ToList();
            dgLecturerClaims.ItemsSource = null;
            dgLecturerClaims.ItemsSource = rejectedClaims;
            ResetButtonColors();
            btnRejected.Background = new SolidColorBrush(Color.FromRgb(0xDC, 0x26, 0x26)); // Darker red
        }

        private void ResetButtonColors()
        {
            btnAll.Background = new SolidColorBrush(Color.FromRgb(0x2C, 0x5A, 0xA0));
            btnPending.Background = new SolidColorBrush(Color.FromRgb(0xF5, 0x9E, 0x0B));
            btnApproved.Background = new SolidColorBrush(Color.FromRgb(0x10, 0xB9, 0x81));
            btnRejected.Background = new SolidColorBrush(Color.FromRgb(0xEF, 0x44, 0x44));
        }

        private void RefreshDataGrids()
        {
            dgLecturerClaims.ItemsSource = null;
            dgLecturerClaims.ItemsSource = claims;

            // Coordinator view only shows pending claims
            var pendingClaims = claims.Where(c => c.Status == "Pending").ToList();
            dgPendingClaims.ItemsSource = null;
            dgPendingClaims.ItemsSource = pendingClaims;

            UpdateStatusSummary();
        }

        private void UpdateStatusSummary()
        {
            var pendingCount = claims.Count(c => c.Status == "Pending");
            var approvedCount = claims.Count(c => c.Status == "Approved");
            var rejectedCount = claims.Count(c => c.Status == "Rejected");
            var totalCount = claims.Count;

            // Update button texts
            btnAll.Content = $"📊 All ({totalCount})";
            btnPending.Content = $"⏳ Pending ({pendingCount})";
            btnApproved.Content = $"✅ Approved ({approvedCount})";
            btnRejected.Content = $"❌ Rejected ({rejectedCount})";

            // Update quick status display
            txtQuickPending.Text = $"{pendingCount} Pending";
            txtQuickApproved.Text = $"{approvedCount} Approved";
            txtQuickRejected.Text = $"{rejectedCount} Rejected";
        }
    }

    
}