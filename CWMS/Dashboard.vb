Imports System.Data.SqlClient
Imports System.Drawing.Drawing2D
Imports System.Runtime.InteropServices
Imports System.Windows.Forms.VisualStyles.VisualStyleElement
Imports System.Windows.Forms.VisualStyles.VisualStyleElement.TaskbarClock

Public Class Dashboard
    'picturebox round corners
    Private Sub RoundCorners(pb As PictureBox, radius As Integer)
        Dim path As New GraphicsPath()

        path.StartFigure()
        path.AddArc(0, 0, radius, radius, 180, 90) ' top-left
        path.AddArc(pb.Width - radius, 0, radius, radius, 270, 90) ' top-right
        path.AddArc(pb.Width - radius, pb.Height - radius, radius, radius, 0, 90) ' bottom-right
        path.AddArc(0, pb.Height - radius, radius, radius, 90, 90) ' bottom-left
        path.CloseFigure()

        pb.Region = New Region(path)
    End Sub

    ' picturebox1 round corners
    Private Sub PictureBox1_Resize(sender As Object, e As EventArgs) Handles PictureBox1.Resize
        RoundCorners(PictureBox1, 20)
    End Sub
    'picturebox2 round corners
    Private Sub PictureBox2_Resize(sender As Object, e As EventArgs) Handles PictureBox2.Resize
        RoundCorners(PictureBox2, 20)
    End Sub

    'Panel Round Corners
    <DllImport("Gdi32.dll", EntryPoint:="CreateRoundRectRgn")>
    Private Shared Function CreateRoundRectRgn(
    ByVal nLeftRect As Integer,
    ByVal nTopRect As Integer,
    ByVal nRightRect As Integer,
    ByVal nBottomRect As Integer,
    ByVal nWidthEllipse As Integer,
    ByVal nHeightEllipse As Integer) As IntPtr
    End Function

    Private Sub Form1_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Panel1.Region = Region.FromHrgn(CreateRoundRectRgn(0, 0, Panel1.Width, Panel1.Height, 30, 30))
        loadslots()
    End Sub


    'Day 
    Private Sub Panel2_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Dim Today As Date = Date.Today
        Dim dayName As String = Today.DayOfWeek.ToString()
        Daymain.Text = dayName

    End Sub

    'Date 
    Private Sub Timer1_Tick(sender As Object, e As EventArgs) Handles Timer1.Tick
        Dts.Text = CDate(Date.Now.ToString("MM/dd/yy"))
    End Sub

    'Time
    Private Sub Timer2_Tick(sender As Object, e As EventArgs) Handles Timer2.Tick
        Time.Text = Date.Now.ToString("HH:mm:ss")
    End Sub





    'Start Button
    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        With Start
            .TopLevel = False
            Panel1.Controls.Add(Start)
            Payment.Close()
            GenTransaction.Close()
            GenEmReport.Close()
            GenComReport.Close()
            .BringToFront()
            .Show()
            Time.Show()
            Dts.Show()

        End With
    End Sub

    'Payment Button
    Private Sub Button3_Click(sender As Object, e As EventArgs) Handles Button3.Click
        With Staff_logs
            .TopLevel = False
            Panel1.Controls.Add(Staff_logs)
            Start.Close()
            GenTransaction.Close()
            GenEmReport.Close()
            GenComReport.Close()
            .BringToFront()
            .Show()
            Time.Show()
            Dts.Show()

        End With
    End Sub

    'Generate Transaction Button
    Private Sub Button4_Click(sender As Object, e As EventArgs) Handles Button4.Click
        With Customer_Manager
            .TopLevel = False
            Panel1.Controls.Add(Customer_Manager)
            Payment.Close()
            Start.Close()
            GenEmReport.Close()
            GenComReport.Close()
            .BringToFront()
            .Show()
            Time.Show()
            Dts.Show()

        End With
    End Sub

    'Generate Employee Report Button
    Private Sub Button2_Click(sender As Object, e As EventArgs) Handles Button2.Click
        With ServiceManagement
            .TopLevel = False
            Panel1.Controls.Add(ServiceManagement)
            Payment.Close()
            GenTransaction.Close()
            Start.Close()
            GenComReport.Close()
            .BringToFront()
            .Show()
            Time.Show()
            Dts.Show()

        End With
    End Sub

    'Generate Company Report Button
    Private Sub Button5_Click(sender As Object, e As EventArgs) Handles Button5.Click
        With GenComReport
            .TopLevel = False
            Panel1.Controls.Add(GenComReport)
            Payment.Close()
            GenTransaction.Close()
            GenEmReport.Close()
            Start.Close()
            .BringToFront()
            .Show()
            Time.Show()
            Dts.Show()

        End With
    End Sub



    'Clickable for PictureBox2
    Private Sub PictureBox2_Click(sender As Object, e As EventArgs) Handles PictureBox2.Click
        GenComReport.Close()
        GenEmReport.Close()
        GenTransaction.Close()
        Payment.Close()
        Start.Close()

    End Sub
    'Cursor for PictureBox2
    Private Sub Dashboard_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        PictureBox2.Cursor = Cursors.Hand
    End Sub

    Private Sub Button6_Click(sender As Object, e As EventArgs) Handles Button6.Click

        Dim result As DialogResult = MessageBox.Show("Are you sure you want to logout?", "Logout", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
        If result = DialogResult.Yes Then
            Me.Hide()
            Login.Show()
            Login.Resetlogin()
            Application.Restart()
        End If
    End Sub

    Sub loadslots()
        FlowLayoutPanel1.Controls.Clear()
        Dim query As String = "
        SELECT 
            A.Slot,
            ISNULL(B.Status, 'Available') AS SlotStatus,
            LTRIM(RTRIM(CONCAT(C.Fname, ' ', C.Lname, ' ', C.Extension))) AS Staff,
            ISNULL(D.plateNumber, '') AS PlateNumber
        FROM slot_tbl AS A
        LEFT JOIN Service_progress AS B 
            ON B.SlotNumber = A.Slot 
            AND B.Status IN ('On Progress', 'On going')
        LEFT JOIN Staff_Tbl AS C 
            ON C.Staffid = B.Staffid
        LEFT JOIN vehicle_reg AS D 
            ON D.rec = B.VID
        ORDER BY A.Slot ASC;"

        ' Clear existing cards before reloading
        FlowLayoutPanel1.Controls.Clear()

        Try

            Using cmd As New SqlCommand(query, sqlconn)
                Using reader As SqlDataReader = cmd.ExecuteReader()
                    While reader.Read()
                        Dim slotRaw As String = reader("Slot").ToString().Trim()
                        Dim slotNum As String = slotRaw.Replace("Slot", "").Trim()
                        Dim status As String = reader("SlotStatus").ToString()
                        Dim staff As String = reader("Staff").ToString()
                        Dim plate As String = reader("PlateNumber").ToString()

                        ' 1. Create the Card Panel
                        Dim pnl As New Panel With {
                                .Size = New Size(220, 110),
                                .BackColor = Color.FromArgb(185, 211, 238),
                                .BorderStyle = BorderStyle.FixedSingle,
                                .Margin = New Padding(6)
                            }

                        ' 2. Create Plate Number Label (Top-Left)
                        Dim lblPlate As New Label With {
                                .Text = If(status = "Available", "Plate Number", plate),
                                .Font = New Font("Segoe UI", 10, FontStyle.Bold),
                                .Location = New Point(12, 12),
                                .AutoSize = True
                            }

                        ' 3. Create Status Label (Top-Right)
                        Dim lblStatus As New Label With {
                                .Text = status,
                                .Font = New Font("Segoe UI", 9, FontStyle.Regular),
                                .ForeColor = If(status = "Available", Color.Black, Color.Green),
                                .Location = New Point(135, 14),
                                .AutoSize = True
                            }

                        ' 4. Create Staff Name Label (Middle-Left)
                        Dim lblStaff As New Label With {
                                .Text = If(status = "Available", "Staff Name", If(String.IsNullOrWhiteSpace(staff), "No Staff", staff)),
                                .Font = New Font("Segoe UI", 9, FontStyle.Regular),
                                .Location = New Point(12, 40),
                                .AutoSize = True
                            }

                        Dim isJobInProgress As Boolean = (status <> "Available")

                        Dim btnSlot As New System.Windows.Forms.Button With {
                        .Text = "Slot " & slotNum,
                        .Size = New Size(194, 26),
                        .Location = New Point(12, 72),
                        .BackColor = If(isJobInProgress, Color.White, Color.LightGray),
                        .FlatStyle = FlatStyle.Standard,
                        .Enabled = isJobInProgress,
                        .Tag = slotNum
                            }
                        AddHandler btnSlot.Click, AddressOf SlotButton_Click

                        ' Add all controls to the card, then add the card to FlowLayoutPanel1
                        pnl.Controls.Add(lblPlate)
                        pnl.Controls.Add(lblStatus)
                        pnl.Controls.Add(lblStaff)
                        pnl.Controls.Add(btnSlot)

                        FlowLayoutPanel1.Controls.Add(pnl)
                    End While
                End Using
            End Using

        Catch ex As Exception
            MessageBox.Show("Error loading slots: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub
    Private Sub SlotButton_Click(sender As Object, e As EventArgs)
        Dim clickedButton As System.Windows.Forms.Button = DirectCast(sender, System.Windows.Forms.Button)
        Dim selectedSlot As String = "Slot " + clickedButton.Tag.ToString()
        Dim confirm = MsgBox("Do you want make this job progress complete?", MsgBoxStyle.YesNo)
        If confirm = MsgBoxResult.Yes Then
            deleteonprogress(selectedSlot)
            updateslot(selectedSlot)
            loadslots()
            MsgBox("Slots Have been update", MsgBoxStyle.Information)
        End If

    End Sub
    Sub deleteonprogress(ByVal slotnumber As String)

        query = "Delete from Service_progress where SlotNumber = '" & slotnumber & "'"
        cmd = New SqlCommand(query, sqlconn)
        cmd.ExecuteNonQuery()
        cmd.Dispose()

    End Sub
    Sub updateslot(ByVal slotnumber As String)
        query = "Update slot_tbl set Status = 'Available' where Slot = '" & slotnumber & "'"
        cmd = New SqlCommand(query, sqlconn)
        cmd.ExecuteNonQuery()
        cmd.Dispose()
    End Sub
    Private Sub Panel1_Paint(sender As Object, e As PaintEventArgs) Handles Panel1.Paint

    End Sub

    Private Sub PictureBox4_Click(sender As Object, e As EventArgs) Handles PictureBox4.Click
        Application.Exit()
    End Sub

    Private Sub Button7_Click(sender As Object, e As EventArgs) Handles Button7.Click
        With Staff_register
            .TopLevel = False
            Panel1.Controls.Add(Staff_register)
            Payment.Close()
            GenTransaction.Close()
            GenEmReport.Close()
            Start.Close()
            .BringToFront()
            .Show()
            Time.Show()
            Dts.Show()

        End With
    End Sub

    Private Sub Button8_Click(sender As Object, e As EventArgs) Handles Button8.Click
        Scan.ShowDialog()
    End Sub

    Private Sub Label5_Click(sender As Object, e As EventArgs)

    End Sub
End Class