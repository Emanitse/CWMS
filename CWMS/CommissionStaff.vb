Imports System.Data.Sql
Imports System.Data.SqlClient


Public Class CommissionStaff

    Private Sub CommissionStaff_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Connect()
        loadcommission()
        AutoNumber()
        counttotal()
    End Sub
    Sub loadcommission()
        DataGridView1.Rows.Clear()
        str = "Select * from Commission_tbl where StaffId = '" & TextBox1.Text & "' and ServiceDate Between '" & DateTimePicker1.Value & "' 
                and  '" & DateTimePicker2.Value & "' and Status = 'Pending'"
        cmd = New SqlCommand(str, sqlconn)
        dr = cmd.ExecuteReader
        While dr.Read
            DataGridView1.Rows.Add(dr.Item("TransactionNumber"), CDate(dr.Item("ServiceDate").ToString()).ToString("MM/dd/yyyy"), dr.Item("Commission"), dr.Item("Status"))
        End While
        dr.Close()
        cmd.Dispose()
    End Sub
    Sub counttotal()
        Dim totalearnings As Decimal = 0
        Dim days As Integer = (DateTimePicker2.Value.Date - DateTimePicker1.Value.Date).Days
        Label8.Text = days.ToString
        Label9.Text = DataGridView1.Rows.Count
        For Each x As DataGridViewRow In DataGridView1.Rows
            totalearnings += x.Cells(2).Value
        Next
        Label10.Text = totalearnings.ToString("N2")
    End Sub
    Private Sub Button2_Click(sender As Object, e As EventArgs) Handles Button2.Click
        Me.Close()
    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        If DataGridView1.Rows.Count = 0 Then
            MsgBox("No record found!", MsgBoxStyle.Information, "Information")
        Else
            updatecommission()
            savepayslip()
            Payslip.ShowDialog()
            CreateNewAutoNumber()
            AutoNumber()
            loadcommission()
            CommissionSumRep.generatecommission()
        End If
    End Sub
    Sub updatecommission()
        query = "Update Commission_tbl set Status = 'Received', ReceiveDate = CAST(GETDATE() as date) where staffid = '" & TextBox1.Text & "' and 
                ServiceDate Between '" & DateTimePicker1.Value & "' and '" & DateTimePicker2.Value & "'"
        cmd = New SqlCommand(query, sqlconn)
        cmd.ExecuteNonQuery()
        cmd.Dispose()
    End Sub
    Sub savepayslip()
        query = "Insert Into Payslip_tbl (RecNumber,ReleaseDate,datefrom,dateto,NOD,TotalEarnings,Staffid,userstamp) values
                    (@RecNumber,@ReleaseDate,@datefrom,@dateto,@NOD,@TotalEarnings,@Staffid,@userstamp)"
        cmd = New SqlCommand(query, sqlconn)
        With cmd
            .Parameters.AddWithValue("@RecNumber", TextBox3.Text)
            .Parameters.AddWithValue("@ReleaseDate", CDate(Date.Now.ToString()).ToString("MM/dd/yyyy"))
            .Parameters.AddWithValue("@datefrom", CDate(DateTimePicker1.Value.ToString()).ToString("MM/dd/yyyy"))
            .Parameters.AddWithValue("@dateto", CDate(DateTimePicker2.Value.ToString()).ToString("MM/dd/yyyy"))
            .Parameters.AddWithValue("@NOD", Label8.Text)
            .Parameters.AddWithValue("@TotalEarnings", CDec(Label10.Text))
            .Parameters.AddWithValue("@Staffid", TextBox1.Text)
            .Parameters.AddWithValue("@userstamp", Fname.ToString)
        End With
        cmd.ExecuteNonQuery()
        cmd.Dispose()
    End Sub

    Sub CreateNewAutoNumber()
        Try
            Dim cmd As New SqlCommand
            With cmd
                .Connection = sqlconn
                .CommandText = "SP_AutoNumber" '// Name ng stored procedure ng autonumber
                .CommandType = CommandType.StoredProcedure
                .Parameters.AddWithValue("@pfx", "REF") '//prefix Char ng autonumber sakin kasi Event kaya EVT
            End With
            cmd.ExecuteScalar()
            cmd.Dispose()
        Catch ex As Exception
            MsgBox(ex.Message)
        End Try
    End Sub

    Sub AutoNumber()

        Dim number As String
        str = "SELECT Max(NewNumber) FROM Autonumber where pfx = @pfx" '// table name ng autonumber
        cmd = New SqlClient.SqlCommand(str, sqlconn)
        With cmd
            .Parameters.AddWithValue("@Pfx", "REF") '//prefix Char ng autonumber sakin kasi Event kaya EVT
            If IsDBNull(cmd.ExecuteScalar) Then
                CreateNewAutoNumber()
                Dim number1 As String
                str = "SELECT Max(NewNumber) FROM Autonumber where pfx = @pfx" '// table name ng autonumber
                cmd = New SqlClient.SqlCommand(str, sqlconn)
                With cmd
                    .Parameters.AddWithValue("@pfx", "REF") '//prefix Char ng autonumber sakin kasi Event kayaEVT
                    number1 = Convert.ToString(cmd.ExecuteScalar)
                    TextBox3.Text = number1 '// sang textbox mo o Object lalagay

                End With
                cmd.ExecuteNonQuery()
                cmd.Dispose()
            Else
                number = Convert.ToString(cmd.ExecuteScalar)
                TextBox3.Text = number '// sang textbox mo o Object lalagay

            End If

        End With
        cmd.ExecuteNonQuery()
        cmd.Dispose()

    End Sub
End Class