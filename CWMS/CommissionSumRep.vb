
Imports System.Data.Sql
Imports System.Data.SqlClient

Public Class CommissionSumRep

    Private Sub CommissionSumRep_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Connect()
        DateTimePicker1.MaxDate = Date.Now
        ComboBox1.SelectedIndex = 0
        generatecommission()
        commissiondata()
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