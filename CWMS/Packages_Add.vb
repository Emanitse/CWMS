Imports System.Data.Sql
Imports System.Data.SqlClient
Imports System.Windows.Interop
Public Class Packages_Add
    Private Sub Packages_Add_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Connect()



    End Sub
    Sub addbuttons()
        Panel2.Controls.Clear()
        Dim btnsave As New Button
        Dim btncncl As New Button
        With btnsave
            .Text = "Add Package"
            .Name = "btn_addpackage"
            .Size = New Size(177, 26)
            .Location = New Point(3, 21)
            .BackColor = Color.RoyalBlue
            .ForeColor = Color.White
            .FlatStyle = FlatStyle.Flat
        End With
        With btncncl
            .Text = "Cancel"
            .Name = "btn_cancel"
            .Size = New Size(177, 26)
            .Location = New Point(214, 21)
            .BackColor = Color.Red
            .ForeColor = Color.Black
            .FlatStyle = FlatStyle.Flat
        End With
        Panel2.Controls.Add(btnsave)
        Panel2.Controls.Add(btncncl)

        AddHandler btnsave.Click, AddressOf save_btn_click
        AddHandler btncncl.Click, AddressOf exit_btn_click

    End Sub
    Private Sub save_btn_click()
        Dim existingPCK As Boolean = False
        Dim exisitingpackage As Boolean = False
        str = "Select * from packages_tbl"
        cmd = New SqlCommand(str, sqlconn)
        dr = cmd.ExecuteReader
        While dr.Read
            If dr("PCK").ToString.Equals(TextBox1.Text) Then
                existingPCK = True
            ElseIf dr("Package").ToString.Equals(TextBox2.Text) Then
                exisitingpackage = True
            End If
        End While
        dr.Close()
        cmd.Dispose()

        If Label7.Text = "0" Then
            MsgBox("Please select at least one service to add to the package.", MsgBoxStyle.Exclamation, "No Service Selected")
        ElseIf exisitingpackage Then
            MsgBox("Package name already exists. Please choose a different name.", MsgBoxStyle.Exclamation, "Duplicate Package Name")
        ElseIf existingPCK = True Then
            MsgBox("Package code already exists. Please choose a different code.", MsgBoxStyle.Exclamation, "Duplicate Package Code")
        ElseIf TextBox2.Text = "" Then
            MsgBox("Please enter a package name.", MsgBoxStyle.Exclamation, "Missing Package Name")
        ElseIf ComboBox2.Text = "" Then
            MsgBox("Please select a vehicle type.", MsgBoxStyle.Exclamation, "Missing Vehicle Type")
        Else
            savepackage()
            savepackageitems()
            CreateNewAutoNumber()
            AutoNumber()
            clearall()
            ServiceManagement.readpackages()
            MsgBox("Package added successfully.", MsgBoxStyle.Information, "Success")
            Me.Close()
        End If

    End Sub
    Sub clearall()

        TextBox2.Clear()
        ComboBox2.SelectedIndex = -1
        DataGridView1.Rows.Clear()
        Panel1.Controls.Clear()
    End Sub

    Sub savepackage()
        query = "Insert into packages_tbl (PCK,Package,v_type,v_small,v_medium,v_large,v_extra,usertsamp,datestamp) values (@PCK,@Package,@v_type,@v_small,@v_medium,@v_large,
                @v_extra,@usertsamp,@datestamp)"
        cmd = New SqlCommand(query, sqlconn)
        With cmd
            .Parameters.AddWithValue("@PCK", TextBox1.Text)
            .Parameters.AddWithValue("@Package", TextBox2.Text)
            .Parameters.AddWithValue("@v_type", ComboBox2.Text)
            .Parameters.AddWithValue("@v_small", Panel1.Controls("txt_small").Text)
            .Parameters.AddWithValue("@v_medium", If(Panel1.Controls.ContainsKey("txt_medium"), Panel1.Controls("txt_medium").Text, DBNull.Value))
            .Parameters.AddWithValue("@v_large", If(Panel1.Controls.ContainsKey("txt_large"), Panel1.Controls("txt_large").Text, DBNull.Value))
            .Parameters.AddWithValue("@v_extra", If(Panel1.Controls.ContainsKey("txt_Extra"), Panel1.Controls("txt_Extra").Text, DBNull.Value))
            .Parameters.AddWithValue("@usertsamp", Fname)
            .Parameters.AddWithValue("@datestamp", Date.Now.ToString)
        End With
        cmd.ExecuteNonQuery()
        cmd.Dispose()
    End Sub
    Sub savepackageitems()
        For Each row As DataGridViewRow In DataGridView1.Rows

            Dim serviceId As String = row.Cells(0).Value.ToString()
            query = "Insert into ServicePackage (PCK,SVC) values (@PCK,@SVC)"
                cmd = New SqlCommand(query, sqlconn)
                With cmd
                    .Parameters.AddWithValue("@PCK", TextBox1.Text)
                    .Parameters.AddWithValue("@SVC", serviceId)

                End With
                cmd.ExecuteNonQuery()
                cmd.Dispose()

        Next
    End Sub
    Private Sub exit_btn_click()
        Me.Close()
        clearall()
        state = ""
    End Sub


    Sub AutoNumber()
        Dim number As String
        str = "SELECT Max(NewNumber) FROM Autonumber where pfx = @pfx"
        cmd = New SqlClient.SqlCommand(str, sqlconn)
        With cmd
            .Parameters.AddWithValue("@pfx", "PCK")
            If IsDBNull(cmd.ExecuteScalar) Then
                CreateNewAutoNumber()
                Dim number1 As String
                str = "SELECT Max(NewNumber) FROM Autonumber where pfx = @pfx"
                cmd = New SqlClient.SqlCommand(str, sqlconn)
                With cmd
                    .Parameters.AddWithValue("@pfx  ", "PCK")
                    number1 = Convert.ToString(cmd.ExecuteScalar)
                    TextBox1.Text = number1
                End With
                cmd.ExecuteNonQuery()
                cmd.Dispose()
            Else
                number = Convert.ToString(cmd.ExecuteScalar)
                TextBox1.Text = number
            End If
        End With
        cmd.ExecuteNonQuery()
        cmd.Dispose()
    End Sub
    Sub load2wopt()
        Panel1.Controls.Clear()

        Dim lbl1 As New Label
        Dim lbl2 As New Label
        Dim smalltxt As New TextBox
        Dim lrgtxt As New TextBox
        With lbl1
            .Name = "lbl_small"
            .Text = "Small"
            .Location = New Point(17, 23)
        End With
        With smalltxt
            .Name = "txt_small"
            .TextAlign = HorizontalAlignment.Right
            .Location = New Point(149, 20)
            .Size = New Size(194, 20)
        End With
        With lbl2
            .Name = "lbl_large"
            .Text = "Large"
            .Location = New Point(17, 49)
        End With
        With lrgtxt
            .Name = "txt_large"
            .TextAlign = HorizontalAlignment.Right
            .Location = New Point(149, 46)
            .Size = New Size(194, 20)
        End With

        With Panel1
            .Controls.Add(lbl1)
            .Controls.Add(smalltxt)
            .Controls.Add(lbl2)
            .Controls.Add(lrgtxt)

        End With
        AddHandler smalltxt.Leave, AddressOf TextBox_DecimalFormat
        AddHandler lrgtxt.Leave, AddressOf TextBox_DecimalFormat

    End Sub

    Private Sub TextBox_DecimalFormat(sender As Object, e As EventArgs)
        Dim currentTextBox As TextBox = CType(sender, TextBox)
        Dim val1 As Decimal

        ' Sinusuri ang text ng textbox na nag-trigger ng event
        If Decimal.TryParse(currentTextBox.Text, val1) Then
            currentTextBox.Text = val1.ToString("F2")
        Else
            currentTextBox.Text = "0.00"
        End If
    End Sub
    Sub load4woptn()

        Panel1.Controls.Clear()

        Dim lbl1 As New Label
        Dim lbl2 As New Label
        Dim lbl3 As New Label
        Dim lbl4 As New Label
        Dim smalltxt As New TextBox
        Dim mdmtxt As New TextBox
        Dim xtrlrg As New TextBox
        Dim lrgtxt As New TextBox
        With lbl1
            .Name = "lbl_small"
            .Text = "Small"
            .Location = New Point(17, 23)
        End With
        With smalltxt
            .Name = "txt_small"
            .TextAlign = HorizontalAlignment.Right
            .Location = New Point(149, 20)
            .Size = New Size(194, 20)
        End With
        With lbl2
            .Name = "lbl_mdm"
            .Text = "Medium"
            .Location = New Point(17, 49)
        End With
        With mdmtxt
            .Name = "txt_medium"
            .TextAlign = HorizontalAlignment.Right
            .Location = New Point(149, 46)
            .Size = New Size(194, 20)
        End With
        With lbl3
            .Name = "lbl_large"
            .Text = "Large"
            .Location = New Point(17, 75)
        End With
        With lrgtxt
            .Name = "txt_large"
            .TextAlign = HorizontalAlignment.Right
            .Location = New Point(149, 72)
            .Size = New Size(194, 20)
        End With
        With lbl4
            .Name = "lbl_extra"
            .Text = "Extra Large"
            .Location = New Point(17, 101)
        End With
        With xtrlrg
            .Name = "txt_Extra"
            .TextAlign = HorizontalAlignment.Right
            .Location = New Point(149, 98)
            .Size = New Size(194, 20)
        End With
        With Panel1
            .Controls.Add(lbl1)
            .Controls.Add(smalltxt)
            .Controls.Add(lbl2)
            .Controls.Add(mdmtxt)
            .Controls.Add(lbl3)
            .Controls.Add(lrgtxt)
            .Controls.Add(lbl4)
            .Controls.Add(xtrlrg)

        End With
        AddHandler smalltxt.Leave, AddressOf TextBox_DecimalFormat
        AddHandler mdmtxt.Leave, AddressOf TextBox_DecimalFormat
        AddHandler lrgtxt.Leave, AddressOf TextBox_DecimalFormat
        AddHandler xtrlrg.Leave, AddressOf TextBox_DecimalFormat

    End Sub


    Sub CreateNewAutoNumber()
        Try
            Dim cmd As New SqlCommand
            With cmd
                .Connection = sqlconn
                .CommandText = "SP_AutoNumber"
                .CommandType = CommandType.StoredProcedure
                .Parameters.AddWithValue("@pfx", "PCK")
            End With
            cmd.ExecuteScalar()
            cmd.Dispose()
        Catch ex As Exception
            MsgBox(ex.Message)
        End Try
    End Sub



    Private Sub ComboBox2_SelectedIndexChanged(sender As Object, e As EventArgs) Handles ComboBox2.SelectedIndexChanged

        If ComboBox2.SelectedIndex = 0 Then
            load2wopt()
        Else
            load4woptn()
        End If
    End Sub

    Private Sub ComboBox1_SelectedIndexChanged(sender As Object, e As EventArgs)


    End Sub

    Private Sub DataGridView1_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellContentClick


        Dim i As Integer = DataGridView1.CurrentRow.Index
        If e.ColumnIndex = 3 Then

            DataGridView1.Rows.RemoveAt(i)
            Label7.Text = DataGridView1.Rows.Count.ToString
        End If
    End Sub

    Private Sub DataGridView1_CurrentCellDirtyStateChanged(sender As Object, e As EventArgs) Handles DataGridView1.CurrentCellDirtyStateChanged

    End Sub

    Private Sub DataGridView1_DataMemberChanged(sender As Object, e As EventArgs) Handles DataGridView1.DataMemberChanged

    End Sub

    Private Sub DataGridView1_CellValueChanged(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellValueChanged




    End Sub

    Sub updatebuttons()
        Panel2.Controls.Clear()
        Dim btnupdate As New Button
        Dim btncncl As New Button
        With btnupdate
            .Text = "Update Package"
            .Name = "btn_updatepackage"
            .Size = New Size(177, 26)
            .Location = New Point(3, 21)
            .BackColor = Color.DarkGreen
            .ForeColor = Color.White
            .FlatStyle = FlatStyle.Flat
        End With
        With btncncl
            .Text = "Cancel"
            .Name = "btn_cancel"
            .Size = New Size(177, 26)
            .Location = New Point(214, 21)
            .BackColor = Color.Red
            .ForeColor = Color.Black
            .FlatStyle = FlatStyle.Flat
        End With
        Panel2.Controls.Add(btnupdate)
        Panel2.Controls.Add(btncncl)

        AddHandler btnupdate.Click, AddressOf update_btn_click
        AddHandler btncncl.Click, AddressOf exit_btn_click

    End Sub

    Private Sub update_btn_click()
        resetpackageservice()

        If TextBox2.Text = "" Then
            MsgBox("Please enter a package name.", MsgBoxStyle.Exclamation, "Missing Package Name")
        ElseIf ComboBox2.Text = "" Then
            MsgBox("Please select a vehicle type.", MsgBoxStyle.Exclamation, "Missing Vehicle Type")
        ElseIf DataGridView1.Rows.Count = 0 Then
            MsgBox("Please select at least one service to add to the package.", MsgBoxStyle.Exclamation, "No Service Selected")
        Else
            updatepackage()
            For Each row As DataGridViewRow In DataGridView1.Rows
                Dim serviceId As String = row.Cells(0).Value.ToString()
                updatepackageservice(serviceId)
            Next
            ServiceManagement.readpackages()
            MsgBox("Package updated successfully.", MsgBoxStyle.Information, "Success")
            Me.Close()
        End If
    End Sub

    Sub updatepackage()
        Dim txtsmall As TextBox = CType(Panel1.Controls.Find("txt_small", True).FirstOrDefault(), TextBox)
        Dim txtmedium As TextBox = CType(Panel1.Controls.Find("txt_medium", True).FirstOrDefault(), TextBox)
        Dim txtlarge As TextBox = CType(Panel1.Controls.Find("txt_large", True).FirstOrDefault(), TextBox)
        Dim txtextra As TextBox = CType(Panel1.Controls.Find("txt_Extra", True).FirstOrDefault(), TextBox)
        query = "Update packages_tbl set Package = @Package, v_type = @v_type, v_small = @v_small, v_medium = @v_medium, v_large = @v_large, v_extra = @v_extra where PCK = @PCK"
        cmd = New SqlCommand(query, sqlconn)
        With cmd
            .Parameters.AddWithValue("@PCK", TextBox1.Text)
            .Parameters.AddWithValue("@Package", TextBox2.Text)
            .Parameters.AddWithValue("@v_type", ComboBox2.Text)
            .Parameters.AddWithValue("@v_small", txtsmall.Text)
            .Parameters.AddWithValue("@v_medium", txtmedium.Text)
            .Parameters.AddWithValue("@v_large", txtlarge.Text)
            .Parameters.AddWithValue("@v_extra", txtextra.Text)
        End With
        cmd.ExecuteNonQuery()
        cmd.Dispose()
    End Sub
    Sub resetpackageservice()
        query = "Delete from ServicePackage where PCK = @PCK"
        cmd = New SqlCommand(query, sqlconn)
        cmd.Parameters.AddWithValue("@PCK", TextBox1.Text)
        cmd.ExecuteNonQuery()
        cmd.Dispose()
    End Sub
    Sub updatepackageservice(ByVal svc As String)


        query = "Insert into ServicePackage (PCK,SVC) values (@PCK,@SVC)"
        cmd = New SqlCommand(query, sqlconn)
        With cmd
            .Parameters.AddWithValue("@PCK", TextBox1.Text)
            .Parameters.AddWithValue("@SVC", svc)
        End With
        cmd.ExecuteNonQuery()
        cmd.Dispose()
    End Sub
    Private Sub TextBox3_TextChanged(sender As Object, e As EventArgs)

    End Sub

    Private Sub TextBox3_KeyDown(sender As Object, e As KeyEventArgs)

    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs)

    End Sub

    Private Sub Button1_Click_1(sender As Object, e As EventArgs) Handles Button1.Click
        If ComboBox2.SelectedIndex = -1 Then
            MsgBox("Please Select Vehicle type first", MsgBoxStyle.Critical)
        Else

            Packages_services.StartPosition = FormStartPosition.Manual
            Packages_services.Location = New Point(740, 200)
            Packages_services.ShowDialog()

        End If

    End Sub
End Class