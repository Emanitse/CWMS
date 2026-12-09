Imports System.Data.Sql
Imports System.Data.SqlClient
Imports System.Linq

Public Class CommissionSumRep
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

    Private Sub CommissionSumRep_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Connect()
        DateTimePicker1.MaxDate = Date.Now
        ComboBox1.SelectedIndex = 0
        generatecommission()
        commissiondata()
        CenterWithinPanel1()
    End Sub

    Private Sub CommissionSumRep_Shown(sender As Object, e As EventArgs) Handles Me.Shown
        CenterWithinPanel1()
    End Sub

    Private Sub CommissionSumRep_Resize(sender As Object, e As EventArgs) Handles Me.Resize
        CenterWithinPanel1()
    End Sub

    Sub generatecommission()

        DataGridView1.Rows.Clear()

        str = "SELECT 
    A.Staffid,
    RTRIM(CONCAT(A.Fname, ' ', A.Lname, ' ', A.Extension)) AS Employeename,
    COUNT(B.TransactionNumber) AS [Count service],
    COALESCE(SUM(B.commission), 0) AS [Total Commission], B.ReceiveDate
FROM Staff_Tbl AS A
LEFT JOIN Commission_tbl AS B 
    ON A.Staffid = B.StaffId
WHERE A.Status = 'Active' and B.ServiceDate BETWEEN '" & DateTimePicker1.Value & "' and '" & DateTimePicker2.Value & "' and B.Status = '" & ComboBox1.Text & "'
GROUP BY 
    A.Staffid, 
    A.Fname, 
    A.Lname, 
    A.Extension,
	B.ReceiveDate;
;"
        cmd = New SqlCommand(str, sqlconn)
        dr = cmd.ExecuteReader
        While dr.Read
            DataGridView1.Rows.Add(dr.Item("Staffid"), dr.Item("Employeename"), dr.Item("Count service"), dr.Item("Total Commission"), "view", dr("ReceiveDate"))
        End While
        dr.Close()
        cmd.Dispose()

    End Sub

    Sub commissiondata()
        If ComboBox1.SelectedIndex = 0 Then
            DataGridView1.Columns(4).Visible = True
            DataGridView1.Columns(5).Visible = False
        Else
            DataGridView1.Columns(4).Visible = False
            DataGridView1.Columns(5).Visible = True
        End If
    End Sub

    Private Sub DateTimePicker1_ValueChanged(sender As Object, e As EventArgs) Handles DateTimePicker1.ValueChanged
        DateTimePicker2.MinDate = CDate(DateTimePicker1.Value)
    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        generatecommission()
    End Sub

    Private Sub Button2_Click(sender As Object, e As EventArgs) Handles Button2.Click
        commissionSummary.ShowDialog()
    End Sub

    Private Sub DataGridView1_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellContentClick

        If e.ColumnIndex = 4 Then

            If ComboBox1.Text.Equals("Received", StringComparison.OrdinalIgnoreCase) Then
                MsgBox("This commission has already been received.", MsgBoxStyle.Information, "Information")
            Else

                Dim i As Integer = DataGridView1.CurrentRow.Index
                With CommissionStaff
                    .TextBox1.Text = DataGridView1.Item(0, i).Value
                    .TextBox2.Text = DataGridView1.Item(1, i).Value
                    .DateTimePicker1.Value = DateTimePicker1.Value
                    .DateTimePicker2.Value = DateTimePicker2.Value
                    .DateTimePicker1.Enabled = False
                    .DateTimePicker2.Enabled = False
                    .ShowDialog()
                End With
            End If

        End If
    End Sub

    Private Sub ComboBox1_SelectedIndexChanged(sender As Object, e As EventArgs) Handles ComboBox1.SelectedIndexChanged
        generatecommission()
        commissiondata()
    End Sub

    Private Sub Button3_Click(sender As Object, e As EventArgs) Handles Button3.Click
        PaymentHistory.ShowDialog()
    End Sub
End Class