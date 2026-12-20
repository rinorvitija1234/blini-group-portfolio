using System.Windows.Forms;
using HospitalManagementSystem.Forms.Admin;
using HospitalManagementSystem.Helpers;
using HospitalManagementSystem.Models;

namespace HospitalManagementSystem.Forms.Nurse
{
    public class NurseWorkspaceForm : Form
    {
        public NurseWorkspaceForm()
        {
            Text = "Nurse Workspace";
            Width = 520;
            Height = 240;
            UiHelper.ApplyFormTheme(this);

            Label info = UiHelper.CreateHeader("Nurse Tools");
            info.Left = 20;
            info.Top = 20;
            Controls.Add(info);

            Label desc = UiHelper.CreateLabel("Per te perditesuar temperaturen, tensionin, shenimet dhe statusin e dhomes, perdorni modulin Rooms.");
            desc.Left = 20;
            desc.Top = 70;
            desc.MaximumSize = new System.Drawing.Size(450, 0);
            Controls.Add(desc);

            Button open = UiHelper.CreateButton("Open Rooms");
            open.Left = 20;
            open.Top = 130;
            open.Click += delegate
            {
                using (RoomsForm form = new RoomsForm(new UserAccount { Role = "Nurse" }))
                {
                    form.ShowDialog(this);
                }
            };
            Controls.Add(open);
        }
    }
}
