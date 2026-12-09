Imports System.Linq
Imports Microsoft.Reporting.WinForms

Public Class Payslip
    Private Function ResolveTargetPanel1() As Control
        If Me.Parent IsNot Nothing AndAlso Not Me.Parent.IsDisposed Then
            Return Me.Parent
        End If

        Dim dashForm As Dashboard = Application.OpenForms().OfType(Of Dashboard)().FirstOrDefault(
            Function(d) d IsNot Nothing AndAlso Not d.IsDisposed AndAlso d.Visible AndAlso d.IsHandleCreated
        )
        If dashForm IsNot Nothing Then
            Dim foundInDash As Control = dashForm.Controls.Find("Panel1", True).FirstOrDefault()
            If foundInDash IsNot Nothing AndAlso Not foundInDash.IsDisposed AndAlso foundInDash.IsHandleCreated Then
                Return foundInDash
            End If
            Return dashForm
        End If

        If Me.Owner IsNot Nothing AndAlso Not Me.Owner.IsDisposed AndAlso Me.Owner.IsHandleCreated Then
            Dim foundInOwner As Control = Me.Owner.Controls.Find("Panel1", True).FirstOrDefault()
            If foundInOwner IsNot Nothing AndAlso Not foundInOwner.IsDisposed AndAlso foundInOwner.IsHandleCreated Then
                Return foundInOwner
            End If
            Return Me.Owner
        End If

        Return Nothing
    End Function

    Private Sub CenterWithinPanel1()
        If Me.IsDisposed OrElse Me.WindowState = FormWindowState.Maximized Then Return

        If Me.Parent IsNot Nothing Then
            Me.Location = New Point(
                Math.Max(0, (Me.Parent.ClientSize.Width - Me.Width) \ 2),
                Math.Max(0, (Me.Parent.ClientSize.Height - Me.Height) \ 2)
            )
            Return
        End If

        Me.StartPosition = FormStartPosition.Manual
        Dim p1 As Control = ResolveTargetPanel1()

        If p1 IsNot Nothing AndAlso p1.Visible AndAlso p1.Width > 0 AndAlso p1.Height > 0 Then
            Dim rect As Rectangle = p1.RectangleToScreen(p1.ClientRectangle)
            Dim x As Integer = rect.Left + (rect.Width - Me.Width) \ 2
            Dim y As Integer = rect.Top + (rect.Height - Me.Height) \ 2

            Dim workArea As Rectangle = Screen.FromRectangle(rect).WorkingArea
            x = Math.Max(workArea.Left, Math.Min(x, workArea.Right - Me.Width))
            y = Math.Max(workArea.Top, Math.Min(y, workArea.Bottom - Me.Height))

            Me.Location = New Point(x, y)
        ElseIf Me.Owner IsNot Nothing AndAlso Not Me.Owner.IsDisposed Then
            Dim x As Integer = Me.Owner.Left + (Me.Owner.Width - Me.Width) \ 2
            Dim y As Integer = Me.Owner.Top + (Me.Owner.Height - Me.Height) \ 2

            Dim workArea As Rectangle = Screen.FromControl(Me.Owner).WorkingArea
            x = Math.Max(workArea.Left, Math.Min(x, workArea.Right - Me.Width))
            y = Math.Max(workArea.Top, Math.Min(y, workArea.Bottom - Me.Height))

            Me.Location = New Point(x, y)
        Else
            Dim workArea As Rectangle = Screen.PrimaryScreen.WorkingArea
            Me.Location = New Point(
                workArea.Left + (workArea.Width - Me.Width) \ 2,
                workArea.Top + (workArea.Height - Me.Height) \ 2
            )
        End If
    End Sub

    Private Sub Payslip_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        CenterWithinPanel1()

        Me.Commission_tblTableAdapter.Fill(Me.DataSet1.Commission_tbl, CommissionStaff.TextBox1.Text, CDate(CommissionStaff.DateTimePicker1.Value.ToString()).ToString("MM/dd/yyyy"), CDate(CommissionStaff.DateTimePicker2.Value.ToString()).ToString("MM/dd/yyyy"))

        Dim parameterdfrom As ReportParameter = New ReportParameter("dfrom", CDate(CommissionSumRep.DateTimePicker1.Value))
        ReportViewer1.LocalReport.SetParameters(parameterdfrom)
        Dim parameterdto As ReportParameter = New ReportParameter("dto", CDate(CommissionSumRep.DateTimePicker2.Value))
        ReportViewer1.LocalReport.SetParameters(parameterdto)
        Dim parameterfname As ReportParameter = New ReportParameter("fname", Fname.ToString)
        ReportViewer1.LocalReport.SetParameters(parameterfname)
        Dim parameterdcount As ReportParameter = New ReportParameter("dcount", CommissionStaff.Label8.Text)
        ReportViewer1.LocalReport.SetParameters(parameterdcount)
        Dim parameterscount As ReportParameter = New ReportParameter("scount", CommissionStaff.Label9.Text)
        ReportViewer1.LocalReport.SetParameters(parameterscount)
        Dim parametersttlearnings As ReportParameter = New ReportParameter("ttlearnings", CommissionStaff.Label10.Text)
        ReportViewer1.LocalReport.SetParameters(parametersttlearnings)
        Dim parametersttlempname As ReportParameter = New ReportParameter("empname", CommissionStaff.TextBox2.Text)
        ReportViewer1.LocalReport.SetParameters(parametersttlempname)
        Dim parametersref As ReportParameter = New ReportParameter("ref", CommissionStaff.TextBox3.Text)
        ReportViewer1.LocalReport.SetParameters(parametersref)
        Me.ReportViewer1.RefreshReport()
    End Sub

    Private Sub Payslip_Shown(sender As Object, e As EventArgs) Handles Me.Shown
        CenterWithinPanel1()
    End Sub

    Private Sub Payslip_Resize(sender As Object, e As EventArgs) Handles Me.Resize
        CenterWithinPanel1()
    End Sub
End Class