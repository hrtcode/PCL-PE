'PCLPE：主页——快速管理启动
Imports System.Windows.Media

Public Class PageHome

    Private IsLoadedOnce As Boolean = False
    Private WithEvents RetryTimer As System.Windows.Threading.DispatcherTimer
    Private RetryCount As Integer = 0

    Private Sub PageHome_Loaded() Handles Me.Loaded
        If IsLoadedOnce Then Return
        IsLoadedOnce = True
        RefreshList()
        '版本列表可能还没加载完，轮询重试
        RetryCount = 0
        RetryTimer = New System.Windows.Threading.DispatcherTimer With {.Interval = New TimeSpan(0, 0, 0, 0, 700)}
        RetryTimer.Start()
    End Sub

    Private Sub RetryTimer_Tick(sender As Object, e As EventArgs) Handles RetryTimer.Tick
        RetryCount += 1
        If HasAnyInstance() Then
            RetryTimer.Stop()
            RefreshList()
        ElseIf RetryCount >= 15 Then
            RetryTimer.Stop()
        ElseIf Not String.IsNullOrEmpty(McFolderSelected) Then
            McInstanceListLoader.Start(McFolderSelected)
        End If
    End Sub

    Private Function HasAnyInstance() As Boolean
        If McInstanceList Is Nothing Then Return False
        For Each Pair In McInstanceList
            If Pair.Value IsNot Nothing AndAlso Pair.Value.Count > 0 Then Return True
        Next
        Return False
    End Function

    ''' <summary>
    ''' 重新生成版本卡片列表。
    ''' </summary>
    Public Sub RefreshList()
        Try
            PanInstances.Children.Clear()
            Dim Instances = GetInstances()
            If Instances.Count = 0 Then
                Dim Empty As New TextBlock With {
                    .Text = "还没有安装任何 Minecraft 版本。去「下载」页装一个吧。",
                    .FontSize = 14, .Opacity = 0.6, .Margin = New Thickness(0, 10, 0, 10), .TextWrapping = TextWrapping.Wrap
                }
                Empty.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrush1")
                PanInstances.Children.Add(Empty)
                Return
            End If
            For Each Instance In Instances
                PanInstances.Children.Add(BuildRow(Instance))
            Next
        Catch ex As Exception
            Logger.Error(ex, "主页刷新版本列表失败", LogBehavior.Toast)
        End Try
    End Sub

    Private Function GetInstances() As List(Of McInstance)
        If McInstanceList Is Nothing OrElse Not McInstanceList.Any(Function(kv) kv.Value IsNot Nothing AndAlso kv.Value.Any) Then
            If Not String.IsNullOrEmpty(McFolderSelected) Then
                McInstanceListLoader.Start(McFolderSelected)
                McInstanceListLoader.WaitForExit()
            End If
        End If
        If McInstanceList Is Nothing Then Return New List(Of McInstance)
        Return McInstanceList.Values.
            Where(Function(l) l IsNot Nothing).
            SelectMany(Function(l) l).
            Where(Function(i) i IsNot Nothing AndAlso i.State <> McInstance.McInstanceState.Error).
            OrderByDescending(Function(i) i Is McInstanceSelected).
            ThenBy(Function(i) i.Name).
            ToList()
    End Function

    ''' <summary>
    ''' 一行版本卡片：名称 + 加载器 + 启动 + 设置。
    ''' </summary>
    Private Function BuildRow(Instance As McInstance) As UIElement
        Dim RowBorder As New Border With {
            .CornerRadius = New CornerRadius(8),
            .Padding = New Thickness(12, 8, 12, 8),
            .Margin = New Thickness(0, 3, 0, 3),
            .Background = New SolidColorBrush(Color.FromArgb(10, 0, 0, 0))
        }
        Dim Row As New Grid
        Row.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
        Row.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})
        Row.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})
        RowBorder.Child = Row

        Dim Info As New StackPanel With {.VerticalAlignment = VerticalAlignment.Center}
        Dim NameText As New TextBlock With {.Text = Instance.Name, .FontSize = 15, .FontWeight = FontWeights.SemiBold, .TextTrimming = TextTrimming.CharacterEllipsis}
        NameText.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrush1")
        Dim KindText As New TextBlock With {.Text = Instance.State.ToString(), .FontSize = 11.5, .Opacity = 0.6, .Margin = New Thickness(0, 2, 0, 0)}
        KindText.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrush1")
        Info.Children.Add(NameText)
        Info.Children.Add(KindText)
        Grid.SetColumn(Info, 0)
        Row.Children.Add(Info)

        Dim BtnLaunch As New MyButton With {
            .Text = "启动", .Height = 30, .MinWidth = 74,
            .Margin = New Thickness(8, 0, 0, 0),
            .ColorType = MyButton.ColorState.Highlight,
            .VerticalAlignment = VerticalAlignment.Center
        }
        AddHandler BtnLaunch.Click, Sub() LaunchInstance(Instance)
        Grid.SetColumn(BtnLaunch, 1)
        Row.Children.Add(BtnLaunch)

        Dim BtnSetup As New MyButton With {
            .Text = "设置", .Height = 30, .MinWidth = 74,
            .Margin = New Thickness(8, 0, 0, 0),
            .VerticalAlignment = VerticalAlignment.Center
        }
        AddHandler BtnSetup.Click,
            Sub()
                PageInstanceLeft.Instance = Instance
                FrmMain.PageChange(FormMain.PageType.InstanceSetup, FormMain.PageSubType.InstanceOverall)
            End Sub
        Grid.SetColumn(BtnSetup, 2)
        Row.Children.Add(BtnSetup)

        Return RowBorder
    End Function

    ''' <summary>
    ''' 选中该版本并启动游戏。
    ''' </summary>
    Private Sub LaunchInstance(Instance As McInstance)
        Try
            McInstanceSelected = Instance
            Logger.Info($"[Home] 从主页启动：{Instance.Name}")
            McLaunchStart()
        Catch ex As Exception
            Logger.Error(ex, "主页启动失败", LogBehavior.Toast)
        End Try
    End Sub

End Class
