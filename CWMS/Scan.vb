Imports System.Data.Sql
Imports System.Data.SqlClient

Public Class Scan
    Private Sub Scan_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Connect()
        txtScan.Focus()
    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        Me.Close()
    End Sub

    Private Sub txtScan_TextChanged(sender As Object, e As EventArgs) Handles txtScan.TextChanged

    End Sub

    Private Sub txtScan_KeyDown(sender As Object, e As KeyEventArgs) Handles txtScan.KeyDown
        If e.KeyCode = Keys.Enter Then
            If txtScan.TextLength = 13 Then
                str = "Select * from Customer_tbl where CID = '" & txtScan.Text & "'"
                cmd = New SqlCommand(str, sqlconn)
                dr = cmd.ExecuteReader
                While dr.Read
                    With Transaction
                        .TextBox2.Text = dr("CID")
                        .TextBox3.Text = dr("FName") + " " + dr("Lname") + " " + dr("Extension")


                    End With
                End While
                dr.Close()
                cmd.Dispose()


                Transaction.ShowDialog()
                Me.Close()
            Else
                MsgBox("Invalid QRCOde")
                txtScan.Clear()
            End If
        End If
    End Sub
End Class