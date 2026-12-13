namespace SPIDERS_UMBRELLA_CORPORATION.UI
{
    partial class Form1
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _masterTimer?.Stop();
                _masterTimer?.Dispose();

                var cts = System.Threading.Interlocked.Exchange(ref _protocolCts, null);
                if (cts != null)
                {
                    try { cts.Cancel(); } catch (System.ObjectDisposedException) { }
                    cts.Dispose();
                }

                _toolTip?.Dispose();
                _scanlinePen?.Dispose();
                _chassisPen?.Dispose();
                _hexOuterPen?.Dispose();
                _hexInnerPen?.Dispose();
                _capillaryPen?.Dispose();
                components?.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Form1));
            this.consoleList = new System.Windows.Forms.ListBox();
            this.lblTitle = new System.Windows.Forms.Label();
            this.lblTelemetry = new System.Windows.Forms.Label();
            this.pnlHeader = new System.Windows.Forms.Panel();
            this.btnClose = new System.Windows.Forms.Button();
            this.txtTargetSector = new System.Windows.Forms.TextBox();
            this.btnBrowseSector = new System.Windows.Forms.Button();
            this.dnaSpinner = new SPIDERS_UMBRELLA_CORPORATION.UI.Controls.DnaHelixSpinner();
            this.sonarRadar = new SPIDERS_UMBRELLA_CORPORATION.UI.Controls.SonarRadar();
            this.ekgMonitor = new SPIDERS_UMBRELLA_CORPORATION.UI.Controls.EkgMonitor();
            this.bioProgressBar = new SPIDERS_UMBRELLA_CORPORATION.UI.Controls.BioProgressBar();
            this.txtPassphrase = new SPIDERS_UMBRELLA_CORPORATION.UI.Controls.BioPassphraseBox();
            this.btnEncrypt = new SPIDERS_UMBRELLA_CORPORATION.UI.Controls.UmbrellaButton();
            this.btnDecrypt = new SPIDERS_UMBRELLA_CORPORATION.UI.Controls.UmbrellaButton();
            this.pnlHeader.SuspendLayout();
            this.SuspendLayout();
            // 
            // consoleList
            // 
            this.consoleList.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(6)))), ((int)(((byte)(8)))), ((int)(((byte)(11)))));
            this.consoleList.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.consoleList.Font = new System.Drawing.Font("Consolas", 8.75F);
            this.consoleList.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(92)))), ((int)(((byte)(242)))), ((int)(((byte)(148)))));
            this.consoleList.IntegralHeight = false;
            this.consoleList.ItemHeight = 14;
            this.consoleList.Location = new System.Drawing.Point(20, 76);
            this.consoleList.Name = "consoleList";
            this.consoleList.Size = new System.Drawing.Size(505, 328);
            this.consoleList.TabIndex = 9;
            // 
            // lblTitle
            // 
            this.lblTitle.AutoSize = true;
            this.lblTitle.Font = new System.Drawing.Font("Consolas", 12.5F, System.Drawing.FontStyle.Bold);
            this.lblTitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(34)))), ((int)(((byte)(52)))));
            this.lblTitle.Location = new System.Drawing.Point(16, 11);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Size = new System.Drawing.Size(387, 20);
            this.lblTitle.TabIndex = 2;
            this.lblTitle.Text = "UMBRELLA CORP // RED QUEEN BIO-CONTAINMENT";
            // 
            // lblTelemetry
            // 
            this.lblTelemetry.AutoSize = true;
            this.lblTelemetry.Font = new System.Drawing.Font("Consolas", 8.25F, System.Drawing.FontStyle.Bold);
            this.lblTelemetry.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(115)))), ((int)(((byte)(230)))), ((int)(((byte)(155)))));
            this.lblTelemetry.Location = new System.Drawing.Point(480, 14);
            this.lblTelemetry.Name = "lblTelemetry";
            this.lblTelemetry.Size = new System.Drawing.Size(283, 13);
            this.lblTelemetry.TabIndex = 1;
            this.lblTelemetry.Text = "HW-BIND: LOCKED | AES-256-HMAC | ENTROPY: LIVE";
            // 
            // pnlHeader
            // 
            this.pnlHeader.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(16)))), ((int)(((byte)(18)))), ((int)(((byte)(22)))));
            this.pnlHeader.Controls.Add(this.btnClose);
            this.pnlHeader.Controls.Add(this.lblTelemetry);
            this.pnlHeader.Controls.Add(this.lblTitle);
            this.pnlHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlHeader.Location = new System.Drawing.Point(0, 0);
            this.pnlHeader.Name = "pnlHeader";
            this.pnlHeader.Size = new System.Drawing.Size(1000, 42);
            this.pnlHeader.TabIndex = 10;
            this.pnlHeader.MouseDown += new System.Windows.Forms.MouseEventHandler(this.Header_MouseDown);
            this.pnlHeader.MouseMove += new System.Windows.Forms.MouseEventHandler(this.Header_MouseMove);
            this.pnlHeader.MouseUp += new System.Windows.Forms.MouseEventHandler(this.Header_MouseUp);
            // 
            // btnClose
            // 
            this.btnClose.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(95)))), ((int)(((byte)(30)))), ((int)(((byte)(35)))));
            this.btnClose.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnClose.Font = new System.Drawing.Font("Consolas", 9.5F, System.Drawing.FontStyle.Bold);
            this.btnClose.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(225)))), ((int)(((byte)(80)))), ((int)(((byte)(90)))));
            this.btnClose.Location = new System.Drawing.Point(956, 6);
            this.btnClose.Name = "btnClose";
            this.btnClose.Size = new System.Drawing.Size(32, 30);
            this.btnClose.TabIndex = 0;
            this.btnClose.Text = "X";
            this.btnClose.Click += new System.EventHandler(this.BtnClose_Click);
            // 
            // txtTargetSector
            // 
            this.txtTargetSector.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(9)))), ((int)(((byte)(11)))), ((int)(((byte)(15)))));
            this.txtTargetSector.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.txtTargetSector.Font = new System.Drawing.Font("Consolas", 8.5F, System.Drawing.FontStyle.Bold);
            this.txtTargetSector.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(135)))), ((int)(((byte)(150)))), ((int)(((byte)(160)))));
            this.txtTargetSector.Location = new System.Drawing.Point(20, 48);
            this.txtTargetSector.Name = "txtTargetSector";
            this.txtTargetSector.ReadOnly = true;
            this.txtTargetSector.Size = new System.Drawing.Size(394, 21);
            this.txtTargetSector.TabIndex = 0;
            this.txtTargetSector.TabStop = false;
            this.txtTargetSector.Text = "SECTOR // [SELECT OR DROP TARGET DIRECTORY]";
            // 
            // btnBrowseSector
            // 
            this.btnBrowseSector.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(26)))), ((int)(((byte)(12)))), ((int)(((byte)(16)))));
            this.btnBrowseSector.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnBrowseSector.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(195)))), ((int)(((byte)(28)))), ((int)(((byte)(46)))));
            this.btnBrowseSector.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(58)))), ((int)(((byte)(16)))), ((int)(((byte)(24)))));
            this.btnBrowseSector.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnBrowseSector.Font = new System.Drawing.Font("Consolas", 8.25F, System.Drawing.FontStyle.Bold);
            this.btnBrowseSector.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(215)))), ((int)(((byte)(220)))));
            this.btnBrowseSector.Location = new System.Drawing.Point(420, 47);
            this.btnBrowseSector.Name = "btnBrowseSector";
            this.btnBrowseSector.Size = new System.Drawing.Size(105, 23);
            this.btnBrowseSector.TabIndex = 1;
            this.btnBrowseSector.Text = "[BROWSE...]";
            this.btnBrowseSector.UseVisualStyleBackColor = false;
            this.btnBrowseSector.Click += new System.EventHandler(this.BtnBrowseSector_Click);
            // 
            // dnaSpinner
            // 
            this.dnaSpinner.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(6)))), ((int)(((byte)(8)))), ((int)(((byte)(11)))));
            this.dnaSpinner.Font = new System.Drawing.Font("Consolas", 7.4F, System.Drawing.FontStyle.Bold);
            this.dnaSpinner.HelixColor = System.Drawing.Color.FromArgb(((int)(((byte)(235)))), ((int)(((byte)(25)))), ((int)(((byte)(45)))));
            this.dnaSpinner.Location = new System.Drawing.Point(852, 54);
            this.dnaSpinner.Name = "dnaSpinner";
            this.dnaSpinner.SecondaryStrandColor = System.Drawing.Color.FromArgb(((int)(((byte)(145)))), ((int)(((byte)(20)))), ((int)(((byte)(38)))));
            this.dnaSpinner.Size = new System.Drawing.Size(128, 526);
            this.dnaSpinner.TabIndex = 2;
            // 
            // sonarRadar
            // 
            this.sonarRadar.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(5)))), ((int)(((byte)(9)))), ((int)(((byte)(8)))));
            this.sonarRadar.Font = new System.Drawing.Font("Consolas", 7.2F, System.Drawing.FontStyle.Bold);
            this.sonarRadar.Location = new System.Drawing.Point(542, 54);
            this.sonarRadar.Name = "sonarRadar";
            this.sonarRadar.Size = new System.Drawing.Size(295, 224);
            this.sonarRadar.TabIndex = 3;
            // 
            // ekgMonitor
            // 
            this.ekgMonitor.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(5)))), ((int)(((byte)(9)))), ((int)(((byte)(8)))));
            this.ekgMonitor.Font = new System.Drawing.Font("Consolas", 7.4F, System.Drawing.FontStyle.Bold);
            this.ekgMonitor.Location = new System.Drawing.Point(542, 288);
            this.ekgMonitor.Name = "ekgMonitor";
            this.ekgMonitor.Size = new System.Drawing.Size(295, 202);
            this.ekgMonitor.TabIndex = 4;
            // 
            // bioProgressBar
            // 
            this.bioProgressBar.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(9)))), ((int)(((byte)(12)))));
            this.bioProgressBar.Font = new System.Drawing.Font("Consolas", 8.5F, System.Drawing.FontStyle.Bold);
            this.bioProgressBar.ForeColor = System.Drawing.Color.White;
            this.bioProgressBar.Location = new System.Drawing.Point(20, 414);
            this.bioProgressBar.Name = "bioProgressBar";
            this.bioProgressBar.Size = new System.Drawing.Size(505, 34);
            this.bioProgressBar.TabIndex = 5;
            // 
            // txtPassphrase
            // 
            this.txtPassphrase.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(9)))), ((int)(((byte)(11)))), ((int)(((byte)(15)))));
            this.txtPassphrase.Cursor = System.Windows.Forms.Cursors.IBeam;
            this.txtPassphrase.Font = new System.Drawing.Font("Consolas", 9.75F, System.Drawing.FontStyle.Bold);
            this.txtPassphrase.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(240)))), ((int)(((byte)(245)))), ((int)(((byte)(250)))));
            this.txtPassphrase.Location = new System.Drawing.Point(20, 458);
            this.txtPassphrase.Name = "txtPassphrase";
            this.txtPassphrase.Size = new System.Drawing.Size(505, 32);
            this.txtPassphrase.TabIndex = 6;
            this.txtPassphrase.PassphraseChanged += new System.EventHandler(this.TxtPassphrase_PassphraseChanged);
            // 
            // btnEncrypt
            // 
            this.btnEncrypt.AccentColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(40)))), ((int)(((byte)(58)))));
            this.btnEncrypt.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(148)))), ((int)(((byte)(14)))), ((int)(((byte)(24)))));
            this.btnEncrypt.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnEncrypt.Enabled = false;
            this.btnEncrypt.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnEncrypt.Font = new System.Drawing.Font("Consolas", 11F, System.Drawing.FontStyle.Bold);
            this.btnEncrypt.ForeColor = System.Drawing.Color.White;
            this.btnEncrypt.Location = new System.Drawing.Point(20, 504);
            this.btnEncrypt.Name = "btnEncrypt";
            this.btnEncrypt.Size = new System.Drawing.Size(398, 76);
            this.btnEncrypt.TabIndex = 7;
            this.btnEncrypt.Text = "DEPLOY T-VIRUS [LOCK]";
            this.btnEncrypt.UseVisualStyleBackColor = false;
            this.btnEncrypt.Click += new System.EventHandler(this.BtnEncrypt_Click);
            // 
            // btnDecrypt
            // 
            this.btnDecrypt.AccentColor = System.Drawing.Color.FromArgb(((int)(((byte)(40)))), ((int)(((byte)(215)))), ((int)(((byte)(248)))));
            this.btnDecrypt.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(74)))), ((int)(((byte)(122)))));
            this.btnDecrypt.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnDecrypt.Enabled = false;
            this.btnDecrypt.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnDecrypt.Font = new System.Drawing.Font("Consolas", 11F, System.Drawing.FontStyle.Bold);
            this.btnDecrypt.ForeColor = System.Drawing.Color.White;
            this.btnDecrypt.Location = new System.Drawing.Point(434, 504);
            this.btnDecrypt.Name = "btnDecrypt";
            this.btnDecrypt.Size = new System.Drawing.Size(403, 76);
            this.btnDecrypt.TabIndex = 8;
            this.btnDecrypt.Text = "INJECT ANTI-VIRUS [RESTORE]";
            this.btnDecrypt.UseVisualStyleBackColor = false;
            this.btnDecrypt.Click += new System.EventHandler(this.BtnDecrypt_Click);
            // 
            // Form1
            // 
            this.AllowDrop = true;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(7)))), ((int)(((byte)(8)))), ((int)(((byte)(11)))));
            this.ClientSize = new System.Drawing.Size(1000, 600);
            this.Controls.Add(this.txtTargetSector);
            this.Controls.Add(this.btnBrowseSector);
            this.Controls.Add(this.dnaSpinner);
            this.Controls.Add(this.sonarRadar);
            this.Controls.Add(this.ekgMonitor);
            this.Controls.Add(this.bioProgressBar);
            this.Controls.Add(this.txtPassphrase);
            this.Controls.Add(this.btnEncrypt);
            this.Controls.Add(this.btnDecrypt);
            this.Controls.Add(this.consoleList);
            this.Controls.Add(this.pnlHeader);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Name = "Form1";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.DragDrop += new System.Windows.Forms.DragEventHandler(this.Form1_DragDrop);
            this.DragEnter += new System.Windows.Forms.DragEventHandler(this.Form1_DragEnter);
            this.pnlHeader.ResumeLayout(false);
            this.pnlHeader.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        private System.Windows.Forms.Panel pnlHeader;
        private System.Windows.Forms.Label lblTitle;
        private System.Windows.Forms.Label lblTelemetry;
        private System.Windows.Forms.Button btnClose;
        private System.Windows.Forms.TextBox txtTargetSector;
        private System.Windows.Forms.Button btnBrowseSector;
        private System.Windows.Forms.ListBox consoleList;
        private SPIDERS_UMBRELLA_CORPORATION.UI.Controls.DnaHelixSpinner dnaSpinner;
        private SPIDERS_UMBRELLA_CORPORATION.UI.Controls.SonarRadar sonarRadar;
        private SPIDERS_UMBRELLA_CORPORATION.UI.Controls.EkgMonitor ekgMonitor;
        private SPIDERS_UMBRELLA_CORPORATION.UI.Controls.BioProgressBar bioProgressBar;
        private SPIDERS_UMBRELLA_CORPORATION.UI.Controls.BioPassphraseBox txtPassphrase;
        private SPIDERS_UMBRELLA_CORPORATION.UI.Controls.UmbrellaButton btnEncrypt;
        private SPIDERS_UMBRELLA_CORPORATION.UI.Controls.UmbrellaButton btnDecrypt;
    }
}