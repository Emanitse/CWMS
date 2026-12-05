Imports System.Data.SqlClient

Public Class Staff_logs
    Private WithEvents btnExit As Button
    Private backdropBox As PictureBox
    Private isUpdatingLayout As Boolean = False
    Private isBackdropCaptured As Boolean = False

    Private Sub InitializeExitButton()
        If btnExit IsNot Nothing Then
            PositionTopBarControls()
            Return
        End If

        btnExit = New Button With {
            .Name = "btnExit",
            .Text = "✕",
            .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold),
            .Size = New Size(28, 24),
            .BackColor = Color.IndianRed,
            .ForeColor = Color.White,
            .FlatStyle = FlatStyle.Flat,
            .Cursor = Cursors.Hand,
            .TabStop = False
        }
        btnExit.FlatAppearance.BorderSize = 0

        Me.Controls.Add(btnExit)
        btnExit.BringToFront()
        PositionTopBarControls()
    End Sub

    Private Sub PositionTopBarControls()
        If btnExit Is Nothing Then Return

        Dim marginRight As Integer = 10
        Dim topY As Integer = 6

        btnExit.Location = New Point(Math.Max(10, Me.ClientSize.Width - btnExit.Width - marginRight), topY)
    End Sub

    Private Sub CenterWithinParent()
        If Me.Parent Is Nothing Then Return

        Dim x As Integer = Math.Max(0, (Me.Parent.ClientSize.Width - Me.Width) \ 2)
        Dim y As Integer = Math.Max(0, (Me.Parent.ClientSize.Height - Me.Height) \ 2)
        Me.Location = New Point(x, y)
    End Sub

    Private Sub EnsureBackgroundBlur()
        If isUpdatingLayout OrElse Me.Parent Is Nothing Then Return
        If Me.Parent.ClientSize.Width <= 0 OrElse Me.Parent.ClientSize.Height <= 0 Then Return

        If backdropBox Is Nothing Then
            backdropBox = New PictureBox With {
                .Name = "StaffLogsBackdropBlur",
                .Location = Point.Empty,
                .SizeMode = PictureBoxSizeMode.StretchImage
            }
            Me.Parent.Controls.Add(backdropBox)
        End If

        backdropBox.Size = Me.Parent.ClientSize

        If Not isBackdropCaptured Then
            isUpdatingLayout = True
            Try
                backdropBox.Visible = False
                Me.Visible = False

                Dim snap As New Bitmap(Me.Parent.ClientSize.Width, Me.Parent.ClientSize.Height)
                Me.Parent.DrawToBitmap(snap, New Rectangle(0, 0, snap.Width, snap.Height))

                Dim smallW As Integer = Math.Max(1, snap.Width \ 6)
                Dim smallH As Integer = Math.Max(1, snap.Height \ 6)
                Dim blurred As New Bitmap(snap.Width, snap.Height)

                Using smallBmp As New Bitmap(smallW, smallH)
                    Using gSmall As Graphics = Graphics.FromImage(smallBmp)
                        gSmall.InterpolationMode = Drawing2D.InterpolationMode.HighQualityBilinear
                        gSmall.DrawImage(snap, 0, 0, smallW, smallH)
                    End Using

                    Using gBlur As Graphics = Graphics.FromImage(blurred)
                        gBlur.InterpolationMode = Drawing2D.InterpolationMode.HighQualityBicubic
                        gBlur.DrawImage(smallBmp, 0, 0, blurred.Width, blurred.Height)

                        Using dimBrush As New SolidBrush(Color.FromArgb(75, 15, 23, 42))
                            gBlur.FillRectangle(dimBrush, 0, 0, blurred.Width, blurred.Height)
                        End Using
                    End Using
                End Using

                snap.Dispose()

                If backdropBox.Image IsNot Nothing Then
                    backdropBox.Image.Dispose()
                End If
                backdropBox.Image = blurred
                isBackdropCaptured = True
            Finally
                Me.Visible = True
                backdropBox.Visible = True
                backdropBox.BringToFront()
                Me.BringToFront()
                isUpdatingLayout = False
            End Try
        Else
            backdropBox.Visible = True
            backdropBox.BringToFront()
            Me.BringToFront()
        End If
    End Sub

    Private Sub RemoveBackgroundBlur()
        isBackdropCaptured = False
        If backdropBox IsNot Nothing Then
            If Me.Parent IsNot Nothing AndAlso Me.Parent.Controls.Contains(backdropBox) Then
                Me.Parent.Controls.Remove(backdropBox)
            End If
            If backdropBox.Image IsNot Nothing Then
                backdropBox.Image.Dispose()
            End If
            backdropBox.Dispose()
            backdropBox = Nothing
        End If
    End Sub

    Private Sub ParentContainer_Resize(sender As Object, e As EventArgs)
        If isUpdatingLayout Then Return
        CenterWithinParent()
        If backdropBox IsNot Nothing Then
            backdropBox.Size = Me.Parent.ClientSize
        End If
    End Sub

    Private Sub Staff_logs_ParentChanged(sender As Object, e As EventArgs) Handles Me.ParentChanged
        If isUpdatingLayout Then Return
        CenterWithinParent()
        If Me.Parent IsNot Nothing Then
            AddHandler Me.Parent.Resize, AddressOf ParentContainer_Resize
            EnsureBackgroundBlur()
        End If
    End Sub

    Private Sub Staff_logs_Resize(sender As Object, e As EventArgs) Handles Me.Resize
        PositionTopBarControls()
    End Sub

    Private Sub Staff_logs_VisibleChanged(sender As Object, e As EventArgs) Handles Me.VisibleChanged
        If isUpdatingLayout Then Return
        If Me.Visible AndAlso Me.Parent IsNot Nothing Then
            CenterWithinParent()
            EnsureBackgroundBlur()
        ElseIf Not Me.Visible AndAlso backdropBox IsNot Nothing Then
            backdropBox.Visible = False
        End If
    End Sub

    Private Sub Staff_logs_FormClosing(sender As Object, e As FormClosingEventArgs) Handles Me.FormClosing
        RemoveBackgroundBlur()
    End Sub

    Private Sub btnExit_Click(sender As Object, e As EventArgs) Handles btnExit.Click
        RemoveBackgroundBlur()

        If Application.OpenForms().OfType(Of Dashboard)().Any() Then
            Dashboard.Time.Show()
            Dashboard.Dts.Show()
            Dashboard.loadslots()
        End If

        Me.Close()
    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        ScanFingerPrint.ShowDialog()
    End Sub

    Private Sub Staff_logs_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Me.DoubleBuffered = True
        InitializeExitButton()
        CenterWithinParent()
        EnsureBackgroundBlur()

        Connect()
        Dim readall As String = "Select L.Rec, L.T_date, L.Timelog, L.T_stat, S.Staffid, S.Fname, S.Mname, S.Lname, S.Extension  from Emp_logs as 
                L Inner join Staff_Tbl as S on S.Staffid = L.staff_id where L.T_date = CAST(GETDATE() as date)"
        readLogs(readall)
        DateTimePicker1.MaxDate = Date.Today
        DateTimePicker2.MaxDate = Date.Today
    End Sub

    Sub readLogs(ByVal str As String)
        DataGridView1.Rows.Clear()

        cmd = New SqlClient.SqlCommand(str, sqlconn)
        dr = cmd.ExecuteReader
        While dr.Read
            DataGridView1.Rows.Add(dr("Rec"), dr("Staffid"), dr("Fname") + " " + dr("Mname") + " " + dr("Lname") + " " + dr("Extension"),
                                   CDate(dr("T_date").ToString()).ToString("MM/dd/yyyy"), dr("Timelog"), dr("T_stat"))
        End While
        dr.Close()
        cmd.Dispose()
    End Sub

    Private Sub DataGridView1_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellContentClick

    End Sub

    Private Sub DateTimePicker1_ValueChanged(sender As Object, e As EventArgs)

    End Sub

    Private Sub Button2_Click(sender As Object, e As EventArgs) Handles Button2.Click
        Dim readall As String = "Select L.Rec, L.T_date, L.Timelog, L.T_stat, S.Staffid, S.Fname, S.Mname, S.Lname, S.Extension  from Emp_logs as 
                L Inner join Staff_Tbl as S on S.Staffid = L.staff_id where L.T_date = CAST(GETDATE() as date)"

        readLogs(readall)
    End Sub

    Private Sub Button3_Click(sender As Object, e As EventArgs) Handles Button3.Click
        Dim readonduty As String = "WITH LatestLogs AS (" &
      " SELECT L.Rec,L.staff_id, L.Timelog, L.T_date, L.T_stat, " &
      " S.Staffid, S.Fname, S.Mname, S.Lname, S.Extension, " &
      " ROW_NUMBER() OVER (PARTITION BY L.staff_id ORDER BY L.Timelog DESC) AS rn " &
      " FROM Emp_logs AS L " &
      " INNER JOIN Staff_Tbl AS S ON S.Staffid = L.staff_id " &
      " WHERE L.T_date = CAST(GETDATE() AS date) " &
      ") " &
      "SELECT Rec, Timelog, T_date, T_stat, Staffid, Fname, Mname, Lname, Extension " &
      "FROM LatestLogs " &
      "WHERE rn = 1 AND T_stat = 'IN' " &
      "ORDER BY Timelog DESC"

        readLogs(readonduty)
    End Sub

    Private Sub Button4_Click(sender As Object, e As EventArgs) Handles Button4.Click
        If DateTimePicker2.Value < DateTimePicker1.Value Then
            MessageBox.Show("End date cannot be earlier than start date.", "Invalid Date Range", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        ElseIf DateTimePicker1.Value > DateTimePicker2.Value Then
            MessageBox.Show("Start date cannot be later than end date.", "Invalid Date Range", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        Else
            If ComboBox1.SelectedItem Is Nothing Then
                Dim readbydate As String = "Select L.Rec, L.T_date, L.Timelog, L.T_stat, S.Staffid, S.Fname, S.Mname, S.Lname, S.Extension
                                            from Emp_logs as L Inner join Staff_Tbl as S on S.Staffid = L.staff_id where L.T_date BETWEEN
                                            CAST('" & DateTimePicker1.Value & "' as date) AND CAST('" & DateTimePicker2.Value & "' as date)"
                readLogs(readbydate)

            ElseIf ComboBox1.SelectedIndex = 0 Then
                Dim readbyid As String = "Select L.Rec, L.T_date, L.Timelog, L.T_stat, S.Staffid, S.Fname, S.Mname, S.Lname, S.Extension
                                            from Emp_logs as L Inner join Staff_Tbl as S on S.Staffid = L.staff_id where L.T_date BETWEEN
                                            CAST('" & DateTimePicker1.Value & "' as date) AND CAST('" & DateTimePicker2.Value & "' as date) AND S.Staffid like '%" & TextBox1.Text & "%'"
                readLogs(readbyid)
            ElseIf ComboBox1.SelectedIndex = 1 Then
                Dim readbyname As String = "Select L.Rec, L.T_date, L.Timelog, L.T_stat, S.Staffid, S.Fname, S.Mname, S.Lname, S.Extension
                                            from Emp_logs as L Inner join Staff_Tbl as S on S.Staffid = L.staff_id where L.T_date BETWEEN
                                            CAST('" & DateTimePicker1.Value & "' as date) AND CAST('" & DateTimePicker2.Value & "' as date) AND (S.Fname + ' ' + S.Mname + ' ' + S.Lname) LIKE '%" & TextBox1.Text & "%'"
                readLogs(readbyname)
            ElseIf ComboBox1.SelectedIndex = 2 Then
                Dim Status As String = "Select L.Rec, L.T_date, L.Timelog, L.T_stat, S.Staffid, S.Fname, S.Mname, S.Lname, S.Extension
                                            from Emp_logs as L Inner join Staff_Tbl as S on S.Staffid = L.staff_id where L.T_date BETWEEN
                                            CAST('" & DateTimePicker1.Value & "' as date) AND CAST('" & DateTimePicker2.Value & "' as date) AND L.T_stat  = '" & TextBox1.Text & "'"
                readLogs(Status)
            End If
        End If
    End Sub
End Class