namespace Bench
{
    partial class Form1
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.btnStart = new System.Windows.Forms.Button();
            this.txtUrl = new System.Windows.Forms.TextBox();
            this.numTotalClients = new System.Windows.Forms.NumericUpDown();
            this.numConcurrent = new System.Windows.Forms.NumericUpDown();
            this.lblUrl = new System.Windows.Forms.Label();
            this.lblTotalClients = new System.Windows.Forms.Label();
            this.lblConcurrent = new System.Windows.Forms.Label();
            this.chkDashboardMode = new System.Windows.Forms.CheckBox();
            this.flowLayoutPanel1 = new System.Windows.Forms.FlowLayoutPanel();
            ((System.ComponentModel.ISupportInitialize)(this.numTotalClients)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.numConcurrent)).BeginInit();
            this.SuspendLayout();

            // lblUrl
            this.lblUrl.AutoSize = true;
            this.lblUrl.Location = new System.Drawing.Point(30, 28);
            this.lblUrl.Name = "lblUrl";
            this.lblUrl.Size = new System.Drawing.Size(65, 15);
            this.lblUrl.Text = "Target URL:";

            // txtUrl
            this.txtUrl.Location = new System.Drawing.Point(140, 25);
            this.txtUrl.Name = "txtUrl";
            this.txtUrl.Size = new System.Drawing.Size(300, 23);
            this.txtUrl.Text = "http://100.90.135.95:8800/debug"; // Or your specific target

            // lblTotalClients
            this.lblTotalClients.AutoSize = true;
            this.lblTotalClients.Location = new System.Drawing.Point(30, 68);
            this.lblTotalClients.Name = "lblTotalClients";
            this.lblTotalClients.Size = new System.Drawing.Size(76, 15);
            this.lblTotalClients.Text = "Total Clients:";

            // numTotalClients
            this.numTotalClients.Location = new System.Drawing.Point(140, 65);
            this.numTotalClients.Maximum = new decimal(new int[] { 10000, 0, 0, 0 });
            this.numTotalClients.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            this.numTotalClients.Name = "numTotalClients";
            this.numTotalClients.Size = new System.Drawing.Size(120, 23);
            this.numTotalClients.Value = new decimal(new int[] { 10, 0, 0, 0 });

            // lblConcurrent
            this.lblConcurrent.AutoSize = true;
            this.lblConcurrent.Location = new System.Drawing.Point(30, 108);
            this.lblConcurrent.Name = "lblConcurrent";
            this.lblConcurrent.Size = new System.Drawing.Size(95, 15);
            this.lblConcurrent.Text = "Max Concurrent:";

            // numConcurrent
            this.numConcurrent.Location = new System.Drawing.Point(140, 105);
            this.numConcurrent.Maximum = new decimal(new int[] { 500, 0, 0, 0 });
            this.numConcurrent.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            this.numConcurrent.Name = "numConcurrent";
            this.numConcurrent.Size = new System.Drawing.Size(120, 23);
            this.numConcurrent.Value = new decimal(new int[] { 6, 0, 0, 0 });

            // chkDashboardMode
            this.chkDashboardMode.AutoSize = true;
            this.chkDashboardMode.Location = new System.Drawing.Point(300, 106);
            this.chkDashboardMode.Name = "chkDashboardMode";
            this.chkDashboardMode.Size = new System.Drawing.Size(201, 19);
            this.chkDashboardMode.Text = "Dashboard Mode (Show Screens)";
            this.chkDashboardMode.UseVisualStyleBackColor = true;
            this.chkDashboardMode.Checked = true;

            // btnStart
            this.btnStart.Location = new System.Drawing.Point(140, 145);
            this.btnStart.Name = "btnStart";
            this.btnStart.Size = new System.Drawing.Size(120, 35);
            this.btnStart.Text = "Start Benchmark";
            this.btnStart.UseVisualStyleBackColor = true;
            this.btnStart.Click += new System.EventHandler(this.btnStart_Click);

            // flowLayoutPanel1
            this.flowLayoutPanel1.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.flowLayoutPanel1.AutoScroll = true;
            this.flowLayoutPanel1.BackColor = System.Drawing.Color.FromArgb(15, 15, 20);
            this.flowLayoutPanel1.Location = new System.Drawing.Point(12, 200);
            this.flowLayoutPanel1.Name = "flowLayoutPanel1";
            this.flowLayoutPanel1.Padding = new System.Windows.Forms.Padding(10);
            this.flowLayoutPanel1.Size = new System.Drawing.Size(960, 449);
            this.flowLayoutPanel1.TabIndex = 8;

            // Form1
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(984, 661);
            this.Controls.Add(this.flowLayoutPanel1);
            this.Controls.Add(this.chkDashboardMode);
            this.Controls.Add(this.btnStart);
            this.Controls.Add(this.numConcurrent);
            this.Controls.Add(this.lblConcurrent);
            this.Controls.Add(this.numTotalClients);
            this.Controls.Add(this.lblTotalClients);
            this.Controls.Add(this.txtUrl);
            this.Controls.Add(this.lblUrl);
            this.Name = "Form1";
            this.Text = "Load Tester";
            this.WindowState = System.Windows.Forms.FormWindowState.Maximized; // Force fullscreen

            ((System.ComponentModel.ISupportInitialize)(this.numTotalClients)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.numConcurrent)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Button btnStart;
        private System.Windows.Forms.TextBox txtUrl;
        private System.Windows.Forms.NumericUpDown numTotalClients;
        private System.Windows.Forms.NumericUpDown numConcurrent;
        private System.Windows.Forms.Label lblUrl;
        private System.Windows.Forms.Label lblTotalClients;
        private System.Windows.Forms.Label lblConcurrent;
        private System.Windows.Forms.CheckBox chkDashboardMode;
        private System.Windows.Forms.FlowLayoutPanel flowLayoutPanel1;
    }
}
