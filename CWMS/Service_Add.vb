Imports System.Data.Sql
Imports System.Data.SqlClient
Imports System.Linq
Imports System.Windows.Interop

Public Class Service_Add
    Dim CAT As String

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

    Private Sub Service_Add_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Connect()
        ' AutoNumber()
        ' addbuttons()

        Me.BackColor = Color.PowderBlue
        CenterWithinPanel1()
    End Sub

    Private Sub Service_Add_Shown(sender As Object, e As EventArgs) Handles Me.Shown
        CenterWithinPanel1()
    End Sub

    Private Sub Service_Add_Resize(sender As Object, e As EventArgs) Handles Me.Resize
        CenterWithinPanel1()
    End Sub

    Sub addbuttons()
        Panel2.Controls.Clear()
        Dim btnsave As New Button
        Dim btncncl As New Button
        With btnsave
            .Text = "Add Service"
            .Name = "btn_addservice"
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

    Private Sub TextBox_DecimalFormat(sender As Object, e As EventArgs)
        Dim currentTextBox As TextBox = CType(sender, TextBox)
        Dim val1 As Decimal

        If Decimal.TryParse(currentTextBox.Text, val1) Then
            currentTextBox.Text = val1.ToString("F2")
        Else
            currentTextBox.Text = "0.00"
        End If
    End Sub

    Private Sub exit_btn_click()
        Me.Close()
    End Sub

    Sub loadcategory()
        With ComboBox1
            .Items.Clear()
            str = "SELECT * FROM Category_tbl where v_type = '" & ComboBox2.Text & "' order by CAT ASC"
            cmd = New SqlCommand(str, sqlconn)
            dr = cmd.ExecuteReader
            While dr.Read
                .Items.Add(dr("Category"))
            End While
            dr.Close()
            cmd.Dispose()
        End With
    End Sub

    Sub AutoNumber()
        Dim number As String
        str = "SELECT Max(NewNumber) FROM Autonumber where pfx = @pfx"
        cmd = New SqlClient.SqlCommand(str, sqlconn)
        With cmd
            .Parameters.AddWithValue("@pfx", "SRN")
            If IsDBNull(cmd.ExecuteScalar) Then
                CreateNewAutoNumber()
                Dim number1 As String
                str = "SELECT Max(NewNumber) FROM Autonumber where pfx = @pfx"
                cmd = New SqlClient.SqlCommand(str, sqlconn)
                With cmd
                    .Parameters.AddWithValue("@pfx  ", "SRN")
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

    Sub CreateNewAutoNumber()
        Try
            Dim cmd As New SqlCommand
            With cmd
                .Connection = sqlconn
                .CommandText = "SP_AutoNumber"
                .CommandType = CommandType.StoredProcedure
                .Parameters.AddWithValue("@pfx", "SRN")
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
            loadcategory()
        Else
            load4woptn()
            loadcategory()
        End If
    End Sub

    Sub saveservice()
        Dim txtsmall As TextBox = CType(Panel1.Controls.Find("txt_small", True).FirstOrDefault(), TextBox)
        Dim txtmedium As TextBox = CType(Panel1.Controls.Find("txt_medium", True).FirstOrDefault(), TextBox)
        Dim txtlarge As TextBox = CType(Panel1.Controls.Find("txt_large", True).FirstOrDefault(), TextBox)
        Dim txtextra As TextBox = CType(Panel1.Controls.Find("txt_Extra", True).FirstOrDefault(), TextBox)

        query = "Insert into Service_tbl (SVC,CAT,Servicename,v_type,v_small,v_medium,v_large,v_xtrlrg,user_stamp,date_stamp) values
                                        (@SVC,@CAT,@Servicename,@v_type,@v_small,@v_medium,@v_large,@v_xtrlrg,@user_stamp,@date_stamp)"
        cmd = New SqlCommand(query, sqlconn)
        If ComboBox2.SelectedIndex = 0 Then
            With cmd.Parameters
                .AddWithValue("@SVC", TextBox1.Text)
                .AddWithValue("@CAT", CAT.ToString)
                .AddWithValue("Servicename", TextBox2.Text)
                .AddWithValue("@v_type", ComboBox2.Text)
                .AddWithValue("@v_small", txtsmall.Text)
                .AddWithValue("@v_medium", 0.00)
                .AddWithValue("@v_large", txtlarge.Text)
                .AddWithValue("@v_xtrlrg", 0.00)
                .AddWithValue("@user_stamp", Fname)
                .AddWithValue("@date_stamp", Date.Now)
            End With
        Else
            With cmd.Parameters
                .AddWithValue("@SVC", TextBox1.Text)
                .AddWithValue("@CAT", CAT.ToString)
                .AddWithValue("Servicename", TextBox2.Text)
                .AddWithValue("@v_type", ComboBox2.Text)
                .AddWithValue("@v_small", txtsmall.Text)
                .AddWithValue("@v_medium", txtmedium.Text)
                .AddWithValue("@v_large", txtlarge.Text)
                .AddWithValue("@v_xtrlrg", txtextra.Text)
                .AddWithValue("@user_stamp", Fname)
                .AddWithValue("@date_stamp", Date.Now)
            End With
        End If

        cmd.ExecuteNonQuery()
        cmd.Dispose()
    End Sub

    Private Sub save_btn_click()
        Dim ExistingSVC As Boolean = False
        Dim existing As Boolean = False
        If CAT Is Nothing Then
            MsgBox("Please select category", MsgBoxStyle.Critical)
        Else
            str = "Select * from Service_tbl"
            cmd = New SqlCommand(str, sqlconn)
            dr = cmd.ExecuteReader
            While dr.Read
                If dr("SVC").ToString.Equals(TextBox1.Text) Then
                    ExistingSVC = True
                ElseIf dr("CAT").ToString.Equals(CAT.ToString) And dr("Servicename").ToString.Equals(TextBox2.Text) And
                    dr("v_type").ToString.Equals(ComboBox2.Text) Then
                    existing = True
                End If
            End While
            dr.Close()
            cmd.Dispose()

            If ExistingSVC = True Then
                MsgBox("SVC already exist", MsgBoxStyle.Critical)
            ElseIf existing = True Then
                MsgBox("Service name already exist", MsgBoxStyle.Critical)
            ElseIf TextBox2.Text = "" Then
                MsgBox("Invalid Service name", MsgBoxStyle.Critical)
            ElseIf ComboBox1.Text Is Nothing Then
                MsgBox("Invalid Category", MsgBoxStyle.Critical)
            ElseIf ComboBox2.Text Is Nothing Then
                MsgBox("Invalid Vehicle type", MsgBoxStyle.Critical)
            Else
                saveservice()
                ServiceManagement.readservices()
                CreateNewAutoNumber()
                AutoNumber()
                MsgBox("Service Successfulyy save", MsgBoxStyle.Information)
                cleartext()
            End If
        End If

    End Sub

    Sub cleartext()
        TextBox2.Clear()
        ComboBox1.Text = Nothing
        ComboBox2.Text = Nothing
    End Sub

    Private Sub ComboBox1_SelectedIndexChanged(sender As Object, e As EventArgs) Handles ComboBox1.SelectedIndexChanged
        str = "Select * from Category_tbl where Category = '" & ComboBox1.Text & "'"
        cmd = New SqlCommand(str, sqlconn)
        dr = cmd.ExecuteReader
        While dr.Read
            CAT = dr("CAT").ToString
        End While
        dr.Close()
        cmd.Dispose()

    End Sub

    Sub updatebuttons()
        Dim btnupdate As New Button
        Dim btncncl As New Button
        With btnupdate
            .Text = "Update Service"
            .Name = "btn_updtservice"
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
        If TextBox2.Text = "" Then
            MsgBox("Invalid Service name", MsgBoxStyle.Critical)
        ElseIf ComboBox1.Text Is Nothing Then
            MsgBox("Invalid Category", MsgBoxStyle.Critical)
        ElseIf ComboBox2.Text Is Nothing Then
            MsgBox("Invalid Vehicle type", MsgBoxStyle.Critical)
        Else
            updateservice()
            addbuttons()
            ServiceManagement.readservices()
            AutoNumber()
            cleartext()

            MsgBox("Service Successfulyy update", MsgBoxStyle.Information)

        End If
    End Sub

    Sub updateservice()
        Dim txtsmall As TextBox = CType(Panel1.Controls.Find("txt_small", True).FirstOrDefault(), TextBox)
        Dim txtmedium As TextBox = CType(Panel1.Controls.Find("txt_medium", True).FirstOrDefault(), TextBox)
        Dim txtlarge As TextBox = CType(Panel1.Controls.Find("txt_large", True).FirstOrDefault(), TextBox)
        Dim txtextra As TextBox = CType(Panel1.Controls.Find("txt_Extra", True).FirstOrDefault(), TextBox)

        query = "Update Service_tbl set CAT = @CAT,Servicename = @Servicename,v_type = @v_type,v_small = @v_small,v_medium = @v_medium,
                v_large = @v_large,v_xtrlrg = @v_xtrlrg where SVC = @SVC"
        cmd = New SqlCommand(query, sqlconn)
        If ComboBox2.SelectedIndex = 0 Then
            With cmd.Parameters
                .AddWithValue("@SVC", TextBox1.Text)
                .AddWithValue("@CAT", CAT.ToString)
                .AddWithValue("Servicename", TextBox2.Text)
                .AddWithValue("@v_type", ComboBox2.Text)
                .AddWithValue("@v_small", txtsmall.Text)
                .AddWithValue("@v_medium", 0.00)
                .AddWithValue("@v_large", txtlarge.Text)
                .AddWithValue("@v_xtrlrg", 0.00)

            End With
        Else
            With cmd.Parameters
                .AddWithValue("@SVC", TextBox1.Text)
                .AddWithValue("@CAT", CAT.ToString)
                .AddWithValue("Servicename", TextBox2.Text)
                .AddWithValue("@v_type", ComboBox2.Text)
                .AddWithValue("@v_small", txtsmall.Text)
                .AddWithValue("@v_medium", txtmedium.Text)
                .AddWithValue("@v_large", txtlarge.Text)
                .AddWithValue("@v_xtrlrg", txtextra.Text)

            End With
        End If

        cmd.ExecuteNonQuery()
        cmd.Dispose()
    End Sub
End Class