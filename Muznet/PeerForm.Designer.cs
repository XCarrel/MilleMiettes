namespace MuznetApp
{
    partial class PeerForm
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            lvPeers = new ListView();
            colPeerId = new ColumnHeader();
            colIp = new ColumnHeader();
            colName = new ColumnHeader();
            colSongs = new ColumnHeader();
            colTitles = new ColumnHeader();
            btnRequest = new Button();
            SuspendLayout();
            //
            // lvPeers
            //
            lvPeers.Columns.AddRange(new ColumnHeader[] { colPeerId, colIp, colName, colSongs, colTitles });
            lvPeers.Dock = DockStyle.Fill;
            lvPeers.FullRowSelect = true;
            lvPeers.Name = "lvPeers";
            lvPeers.TabIndex = 0;
            lvPeers.UseCompatibleStateImageBehavior = false;
            lvPeers.View = View.Details;
            //
            // colPeerId
            //
            colPeerId.Text = "Peer";
            colPeerId.Width = 120;
            //
            // colIp
            //
            colIp.Text = "IP";
            colIp.Width = 160;
            //
            // colName
            //
            colName.Text = "Nom";
            colName.Width = 200;
            //
            // colSongs
            //
            colSongs.Text = "Chansons";
            colSongs.TextAlign = HorizontalAlignment.Right;
            colSongs.Width = 80;
            //
            // colTitles
            //
            colTitles.Text = "Titres";
            colTitles.Width = 400;
            //
            // btnRequest
            //
            btnRequest.Dock = DockStyle.Bottom;
            btnRequest.Name = "btnRequest";
            btnRequest.Size = new Size(620, 30);
            btnRequest.TabIndex = 1;
            btnRequest.Text = "Request";
            btnRequest.UseVisualStyleBackColor = true;
            btnRequest.Click += btnRequest_Click;
            //
            // PeerForm
            //
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(620, 325);
            Controls.Add(lvPeers);
            Controls.Add(btnRequest);
            Name = "PeerForm";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "PeerForm";
            FormClosed += PeerForm_FormClosed;
            Shown += PeerForm_Shown;
            ResumeLayout(false);
        }

        #endregion

        private ListView lvPeers;
        private ColumnHeader colPeerId;
        private ColumnHeader colIp;
        private ColumnHeader colName;
        private ColumnHeader colSongs;
        private ColumnHeader colTitles;
        private Button btnRequest;
    }
}
