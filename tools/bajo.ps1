# Corre algo sin estorbar: prioridad mínima y un solo núcleo.
$p = Start-Process -FilePath $args[0] -ArgumentList $args[1..($args.Length-1)] -NoNewWindow -PassThru
$p.PriorityClass = 'Idle'; $p.ProcessorAffinity = 0x800; $p.WaitForExit()
