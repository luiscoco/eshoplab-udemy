local current = redis.call('HGET', KEYS[1], 'version') or ''
if current ~= ARGV[1] then
  return 0
end

redis.call('HSET', KEYS[1], 'version', ARGV[2], 'lines', ARGV[3])
return 1
