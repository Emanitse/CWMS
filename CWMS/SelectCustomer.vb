Imports System.Data.Sql
Imports System.Data.SqlClient
Imports System.IO
Imports System.Windows.Interop


Public Class SelectCustomer
    Private Sub SelectCustomer_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Connect()
        readcustomer()
    End Sub

    Sub readcustomer()
        DataGridView1.Rows.Clear()

        str = "Select * from Customer_tbl order by CID ASC"
        cmd = New SqlCommand(str, sqlconn)
        dr = cmd.ExecuteReader
        While dr.Read
            DataGridView1.Rows.Add(dr("CID"), dr("FName") + " " + dr("Lname") + " " + dr("Extension"), "Select")
        End While
        dr.Close()
        cmd.Dispose()
    End Sub

    Private Sub DataGridView1_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellContentClick
        Dim i As Integer = DataGridView1.CurrentRow.Index
        If e.ColumnIndex = 2 Then
            With Transaction
                .TextBox2.Text = DataGridView1.Item(0, i).Value
                .TextBox3.Text = DataGridView1.Item(1, i).Value
                .readvehicle()
            End With

            Me.Close()

        End If
    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        Me.Close()

    End Sub

    Private Sub TextBox1_TextChanged(sender As Object, e As EventArgs) Handles TextBox1.TextChanged

    End Sub

    Private Sub TextBox1_KeyPress(sender As Object, e As KeyPressEventArgs) Handles TextBox1.KeyPress

        If TextBox1.Text = "" Then
                readcustomer()
            Else
                DataGridView1.Rows.Clear()
                If ComboBox1.SelectedIndex = 0 Then
                    str = "Select * from Customer_tbl where Fname like '%" & Me.TextBox1.Text.Trim & "%'"


                ElseIf ComboBox1.SelectedIndex = 1 Then
                    str = "Select * from Customer_tbl where Lname like '%" & Me.TextBox1.Text.Trim & "%'"
                End If


            cmd = New SqlCommand(str, sqlconn)
                dr = cmd.ExecuteReader
                While dr.Read
                    DataGridView1.Rows.Add(dr("CID"), dr("FName") + " " + dr("Lname") + " " + dr("Extension"), "Select")
                End While
                dr.Close()
                cmd.Dispose()


            End If

    End Sub
End Class