Imports System.ComponentModel
Imports System.Data.SqlClient
Imports System.Net

Public Class Transaction
    Dim tprice As Decimal
    Dim currenttotal As Decimal
    Dim netincome As Decimal
    Dim commission As Decimal
    Dim pymnt As String
    Private Sub Transaction_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Connect()
        readvehicle()
        CreatetransactionNo()
        readavailablestaff()
        readslotavailable()
        Button3.Enabled = False
    End Sub
    Sub readslotavailable()
        ComboBox1.Items.Clear()
        str = "Select * from Slot_tbl where Status = 'Available' order by Slot ASC"
        cmd = New SqlCommand(str, sqlconn)
        dr = cmd.ExecuteReader

        If dr.HasRows Then
            While dr.Read
                ComboBox1.Items.Add(dr("Slot"))
            End While
        Else
            ComboBox1.Items.Add("Queue")
        End If
        dr.Close()
        cmd.Dispose()
    End Sub

    Sub readavailablestaff()
        DataGridView3.Rows.Clear()
        str = "Select * from Staff_Tbl as S inner join Emp_logs as E on S.Staffid = E.staff_id where T_stat = 'IN' and T_date = CAST(GETDATE() as date)"
        cmd = New SqlCommand(str, sqlconn)
        dr = cmd.ExecuteReader
        While dr.Read
            DataGridView3.Rows.Add(dr("Staffid"), dr("Fname") + " " + dr("Lname") + " " + dr("Extension"), dr("T_stat"))
        End While
        dr.Close()
        cmd.Dispose()
    End Sub
    Sub CreatetransactionNo()
        Dim cmd As New SqlCommand
        Dim dt As New DataTable
        Dim da As New SqlDataAdapter
        cmd.CommandText = "USP_CWMS_AutoNo"
        cmd.CommandType = CommandType.StoredProcedure
        cmd.Connection = sqlconn
        dt = New DataTable
        da = New SqlDataAdapter(cmd)

        da.Fill(dt)
        cmd.ExecuteNonQuery()
        cmd.Dispose()


        TextBox1.Text = dt.Rows(0).Item(0).ToString()

    End Sub
    Sub readvehicle()
        DataGridView1.Rows.Clear()

        str = "Select * from vehicle_reg where CID = '" & TextBox2.Text & "'"
        cmd = New SqlClient.SqlCommand(str, sqlconn)
        dr = cmd.ExecuteReader
        While dr.Read
            DataGridView1.Rows.Add(dr("rec"), dr("plateNumber"), dr("v_type"), dr("v_size"), dr("v_color") + " " + dr("v_model"))
        End While
        dr.Close()
        cmd.Dispose()
    End Sub

    Private Sub DataGridView1_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellContentClick
        '  readpackages()
    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        SelectCustomer.ShowDialog()
    End Sub

    Private Sub Button2_Click(sender As Object, e As EventArgs) Handles Button2.Click
        If DataGridView1.Rows.Count = 0 Then
            MsgBox("Please select a vehicle first.", MsgBoxStyle.Exclamation, "No Vehicle Selected")

        Else
            SelectService.ShowDialog()

        End If


    End Sub

    Private Sub DataGridView2_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView2.CellContentClick
        If e.ColumnIndex = 3 Then
            Dim confirm = MsgBox("Are you sure you want to remove this service?", MsgBoxStyle.YesNo + MsgBoxStyle.Question, "Confirm Removal")
            If confirm = MsgBoxResult.Yes Then
                DataGridView2.Rows.RemoveAt(e.RowIndex)
                updatetotals()
            End If
        End If
    End Sub
    Sub updatetotals()
        Label10.Text = DataGridView2.Rows.Count
        tprice = 0
        currenttotal = 0
        For Each x As DataGridViewRow In DataGridView2.Rows
            currenttotal += Convert.ToDecimal(x.Cells(2).Value)
        Next
        ' MsgBox(currenttotal)
        Label12.Text = currenttotal.ToString("N2")


    End Sub
    Private Sub DataGridView1_SelectionChanged(sender As Object, e As EventArgs) Handles DataGridView1.SelectionChanged
        DataGridView2.Rows.Clear()
        Label10.Text = "0"
        Label12.Text = "0.00"
        Label15.Text = "0.00"
        Button3.Enabled = False
    End Sub

    Private Sub DataGridView3_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView3.CellContentClick

    End Sub

    Private Sub ComboBox1_SelectedIndexChanged(sender As Object, e As EventArgs) Handles ComboBox1.SelectedIndexChanged

    End Sub

    Private Sub Button4_Click(sender As Object, e As EventArgs) Handles Button4.Click
        TextBox2.Clear()
        TextBox3.Clear()
        TextBox4.Clear()

        Me.Close()

    End Sub

    Private Sub TextBox4_TextChanged(sender As Object, e As EventArgs) Handles TextBox4.TextChanged

    End Sub

    Private Sub TextBox4_Validated(sender As Object, e As EventArgs) Handles TextBox4.Validated
        pymnt = TextBox4.Text
        Dim tprice As Decimal = CDec(currenttotal)
        Dim payment As Decimal = CDec(Val(TextBox4.Text))
        Dim change As Decimal

        change = payment - tprice


        If change < 0 Then
            Label15.Text = "0.00"
            MsgBox(payment & " is not enough to pay the total amount of " & tprice, MsgBoxStyle.Exclamation, "Insufficient Payment")
        Else
            Label15.Text = change.ToString("N2")
            Button3.Enabled = True
            TextBox4.Text = payment.ToString("N2")
        End If


    End Sub

    Private Sub Button3_Click(sender As Object, e As EventArgs) Handles Button3.Click
        Dim i As Integer = DataGridView1.CurrentRow.Index
        If ComboBox1.Text = Nothing Then
            MsgBox("Please select slotnumber", MsgBoxStyle.Critical)

        Else
            computecommision()

            For Each r As DataGridViewRow In DataGridView3.SelectedRows
                transaction(r.Cells(0).Value)
                savecommision(r.Cells(0).Value)
                If ComboBox1.Text = "Queue" Then

                    saveprogress(r.Cells(0).Value, ComboBox1.Text, "On Queue", DataGridView1.Item(0, i).Value)
                Else
                    saveprogress(r.Cells(0).Value, ComboBox1.Text, "On Progress", DataGridView1.Item(0, i).Value)
                End If


            Next
            For Each x As DataGridViewRow In DataGridView2.Rows
                treceipt(x.Cells(0).Value, x.Cells(2).Value)
            Next
            updateslot()
            readslotavailable()
            TransactionReceipt.ShowDialog()
            CreatetransactionNo()
            Dashboard.loadslots()
        End If


    End Sub
    Sub computecommision()
        netincome = currenttotal * 0.7
        commission = currenttotal * 0.3

    End Sub

    Sub transaction(ByVal staffid As String)

        query = "Insert into Transaction_tbl (TransactionNumber,CID,StaffId,TotalService,TotalAmount,AmountReceived,Change,NetAmount,TransactionDate,UserStamp) values
                (@TransactionNumber,@CID,@StaffId,@TotalService,@TotalAmount,@AmountReceived,@Change,@NetAmount,@TransactionDate,@UserStamp)"
        cmd = New SqlCommand(query, sqlconn)
        With cmd.Parameters
            .AddWithValue("@TransactionNumber", TextBox1.Text)
            .AddWithValue("@CID", TextBox2.Text)
            .AddWithValue("@StaffId", staffid)
            .AddWithValue("@TotalService", Label10.Text)
            .AddWithValue("@TotalAmount", currenttotal)
            .AddWithValue("@AmountReceived", pymnt)
            .AddWithValue("@Change", Label15.Text)
            .AddWithValue("@NetAmount", netincome)
            .AddWithValue("@TransactionDate", Date.Now)
            .AddWithValue("@UserStamp", Fname)

        End With
        cmd.ExecuteNonQuery()
        cmd.Dispose()
    End Sub
    Sub treceipt(ByVal SVC As String, ByVal prc As Decimal)
        query = "Insert into Transaction_receipt (TransactionNumber, SVC, Price) values (@TransactionNumber, @SVC, @Price)"
        cmd = New SqlCommand(query, sqlconn)
        With cmd.Parameters
            .AddWithValue("@TransactionNumber", TextBox1.Text)
            .AddWithValue("@SVC", SVC)
            .AddWithValue("@Price", prc)

        End With
        cmd.ExecuteNonQuery()
        cmd.Dispose()

    End Sub
    Sub savecommision(ByVal staffid As String)
        query = "Insert into Commission_tbl (TransactionNumber,ServiceDate,Staffid,commission,status) values
                  (@TransactionNumber,@ServiceDate,@Staffid,@commission,@status)"
        cmd = New SqlCommand(query, sqlconn)
        With cmd.Parameters
            .AddWithValue("@TransactionNumber", TextBox1.Text)
            .AddWithValue("@ServiceDate", Date.Now)
            .AddWithValue("@Staffid", staffid)
            .AddWithValue("@commission", commission)
            .AddWithValue("@status", "Pending")
        End With
        cmd.ExecuteNonQuery()
        cmd.Dispose()
    End Sub
    Sub updateslot()

        query = "Update slot_tbl set Status = 'Occupied' where Slot = '" & ComboBox1.Text & "'"
        cmd = New SqlCommand(query, sqlconn)
        cmd.ExecuteNonQuery()
        cmd.Dispose()
    End Sub

    Sub saveprogress(ByVal staffid As String, ByVal slotnumber As String, ByVal status As String, ByVal vid As String)
        query = "Insert into Service_progress (TRNumber, Staffid, SlotNumber, Status, VID) values (@TRNumber, @Staffid, @SlotNumber, @Status, @VID)"
        cmd = New SqlCommand(query, sqlconn)
        With cmd.Parameters
            .AddWithValue("@TRNumber", TextBox1.Text)
            .AddWithValue("@Staffid", staffid)
            .AddWithValue("@SlotNumber", slotnumber)
            .AddWithValue("@Status", status)
            .AddWithValue("@VID", vid)
        End With
        cmd.ExecuteNonQuery()
        cmd.Dispose()
    End Sub

    'Private Sub FlowLayoutPanel1_Paint(sender As Object, e As PaintEventArgs)
    '    Dim borderColor As Color = Color.Gray
    '    Dim borderThickness As Integer = 1

    '    ControlPaint.DrawBorder(
    '        e.Graphics,
    '        FlowLayoutPanel1.ClientRectangle,
    '        Color.Transparent, 0, ButtonBorderStyle.None,   ' Left
    '        borderColor, borderThickness, ButtonBorderStyle.Solid, ' Top
    '        Color.Transparent, 0, ButtonBorderStyle.None,   ' Right
    '        borderColor, borderThickness, ButtonBorderStyle.Solid  ' Bottom
    '    )
    'End Sub

    'Private Sub FlowLayoutPanel1_Resize(sender As Object, e As EventArgs)
    '    FlowLayoutPanel1.Invalidate()
    'End Sub
End Class